# Sensor Ingestion and Stateful Rule Evaluation

## Overview

This solution ingests newline-delimited sensor readings (`readings.jsonl`), validates and deduplicates them, evaluates enabled rules loaded from `rules.json`, persists the results in SQL Server, and exposes an aggregation endpoint for acceptable readings.

The solution is organized into five projects:

- **SensorIngestion.Domain** — domain entities, rule definitions, operator contracts, and reading keys.
- **SensorIngestion.Application** — ingestion, rule evaluation, processing orchestration, aggregation, and application abstractions.
- **SensorIngestion.Infrastructure** — JSON file readers, EF Core persistence, entity configurations, and migrations.
- **SensorIngestion.Api** — ASP.NET Core API, startup processing, and dependency registration.
- **SensorIngestion.Tests** — unit tests and a SQL Server integration test.

Target framework: **.NET 11**. Persistence: **SQL Server with EF Core 11**.

## Prerequisites

- .NET 11 SDK
- SQL Server instance accessible to the application
- EF Core CLI (`dotnet-ef`) version 11.0.1 for applying migrations

Install or update the EF CLI if it is not already installed:

```powershell
dotnet tool install --global dotnet-ef --version 11.0.1
```

If it is already installed:

```powershell
dotnet tool update --global dotnet-ef --version 11.0.1
```

## Configuration and running

The default connection string is in `SensorIngestion.Api/appsettings.json`:

```json
{
  "ConnectionStrings": {
    "SensorIngestion": "Server=.;Database=SensorIngestionDb;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  }
}
```

Change it for your SQL Server environment before running the API. Do not commit credentials or production secrets.

From the solution directory:

```powershell
dotnet restore .\SensorIngestion.slnx
dotnet build .\SensorIngestion.slnx --no-restore
```

Apply the included EF Core migration before the first run. The application does not automatically apply migrations:

```powershell
dotnet ef database update --project .\SensorIngestion.Infrastructure\SensorIngestion.Infrastructure.csproj --startup-project .\SensorIngestion.Api\SensorIngestion.Api.csproj
```

Run the API:

```powershell
dotnet run --project .\SensorIngestion.Api\SensorIngestion.Api.csproj
```

On startup, `InitialProcessingHostedService` reads:

- `SensorIngestion.Api/SeedData/readings.jsonl`
- `SensorIngestion.Api/SeedData/rules.json`

The seed files are copied to the build and publish output. Startup processing is idempotent for the same input and rule set: existing readings, classifications, violations, and alerts are not inserted again.

Swagger is enabled in the Development environment.

## Input format and ingestion decisions

`readings.jsonl` contains one JSON object per line. Each reading requires:

- `deviceId` — non-empty string
- `metric` — non-empty string
- `ts` — parseable timestamp containing `Z` or an explicit UTC offset
- `value` — decimal JSON number
- `seq` — 32-bit integer

Malformed JSON, missing or invalid required values, timestamps without an explicit timezone, and timestamps that cannot be parsed are rejected. Rejections retain the source line number and reason and are written to the application log.

### Duplicate policy

The natural reading key is:

```text
(deviceId, metric, timestampUtc, seq)
```

The ingestion policy is **First Wins**: the first valid occurrence of a key is retained and later occurrences are counted as duplicates and discarded.

The parser normalizes timestamps to UTC. Readings are sorted by event timestamp and then sequence before rule evaluation; device and metric are used as deterministic tie-breakers. This makes rule evaluation independent of the original JSONL line order.

For the supplied seed file, the expected ingestion counts are:

| Metric | Count |
|---|---:|
| Total input lines | 2,150 |
| Successfully parsed lines (including duplicates) | 2,141 |
| Invalid lines rejected | 9 |
| Duplicate readings removed | 38 |
| Unique readings passed to evaluation | 2,103 |

## Rule configuration

Rules are loaded from `SeedData/rules.json` at startup. The root must be a JSON array. Each rule has the following core properties:

```json
{
  "id": "pump02-high-pressure",
  "name": "PUMP-02 High Pressure",
  "enabled": true,
  "deviceId": "PUMP-02",
  "metric": "pressure",
  "operator": "GreaterThan",
  "threshold": 10.5
}
```

`deviceId` may be `null` or omitted to apply a rule to every device reporting the specified metric. Operator parameters can be supplied as flat properties (as in the seed file) or inside a `parameters` object.

Supported operators:

| Operator | Violation condition |
|---|---|
| `GreaterThan` | `value > threshold` |
| `GreaterThanOrEqual` | `value >= threshold` |
| `LessThan` | `value < threshold` |
| `LessThanOrEqual` | `value <= threshold` |
| `Equal` | `value == threshold` |
| `Between` | `minValue <= value <= maxValue` |
| `SustainedAbove` | Value remains strictly above `threshold` for at least `durationSeconds`, based on event timestamps |

For `Between`, values inside the inclusive interval are treated as violations; values outside the interval are acceptable for that rule. This is the operator's configured meaning in this implementation.

Disabled rules are skipped. A reading is unacceptable if at least one applicable enabled rule marks it as a violation. A reading with no applicable enabled rule is acceptable.

## SustainedAbove, event ordering, and alerts

`SustainedAbove` groups readings by `(deviceId, metric)` and processes each group in event-time order:

1. An episode starts at the first reading whose value is strictly greater than the threshold.
2. The episode ends when a reading is less than or equal to the threshold. The ending reading's timestamp is used as the episode end time.
3. An episode qualifies when `endTimestamp - startTimestamp >= durationSeconds`.
4. If the input ends while an episode is still above threshold, the last observed high reading's timestamp is used as its end time.
5. Every high reading in a qualifying episode is marked unacceptable and produces a reading-rule violation. A non-qualifying episode does not produce a violation or alert.

The implementation uses the event timestamps in the supplied batch. It does not infer a maximum allowed sampling gap between consecutive readings; elapsed event time between the first and ending observations determines the duration.

One alert is generated for each qualifying episode unless the same rule/device/metric is inside the five-minute cooldown. Cooldown is measured from the event timestamp at which the duration threshold is first reached. An alert is identified by the natural key:

```text
(ruleId, deviceId, metric, startTsUtc)
```

A unique database index enforces this key, and the repository checks existing alerts before insertion. This prevents duplicate alert rows when the same seed file is processed again.

Cooldown tracking is in-memory within one evaluation batch. This application processes the supplied file as a batch at startup; it is not a streaming ingestion service with persisted cross-batch rule state.

## Persistence and idempotency

EF Core stores data in four tables:

- `SensorReadings`
- `ReadingEvaluations`
- `RuleViolations`
- `SensorAlerts`

Unique indexes enforce the natural keys:

- `SensorReadings`: `(DeviceId, Metric, TimestampUtc, Sequence)`
- `ReadingEvaluations`: `SensorReadingId`
- `RuleViolations`: `(SensorReadingId, RuleId)`
- `SensorAlerts`: `(RuleId, DeviceId, Metric, StartTsUtc)`

The repository writes a processing batch in a database transaction. Existing rows are checked before inserts, and database unique indexes provide a final integrity guard.

The processing report's `StoredReadings` is the number of unique readings in the batch that are present in storage after a successful save. `NewReadingsInserted` is the number inserted during the current run; it is zero on an idempotent rerun.

The idempotency guarantee is for reprocessing the same input with the same rule definitions. Existing classifications are not recalculated when rule definitions change; changing rules for already-processed readings would require an explicit re-evaluation/versioning policy.

## Aggregation API

The API exposes:

```http
GET /api/aggregations
```

Required query parameters:

- `deviceId`
- `metric`
- `from`
- `to`
- `bucketSeconds`

Example:

```http
GET /api/aggregations?deviceId=PUMP-01&metric=temperature&from=2025-06-01T08:00:00Z&to=2025-06-01T09:00:00Z&bucketSeconds=60
```

The time range is **`[from, to)`**: `from` is inclusive and `to` is exclusive. Only readings whose persisted classification is acceptable are included. Each returned bucket contains its UTC start time, count, average, minimum, and maximum. Empty buckets are omitted rather than returned with zero counts.

Invalid device/metric values, a non-increasing time range, or a non-positive bucket size result in HTTP 400.

## Tests

Run the test suite:

```powershell
dotnet test .\SensorIngestion.slnx --verbosity minimal
```

The repository integration test uses SQL Server and requires `SENSOR_INGESTION_TEST_CONNECTION`. In PowerShell, for a local Windows-authenticated SQL Server:

```powershell
$env:SENSOR_INGESTION_TEST_CONNECTION = "Server=.;Integrated Security=True;TrustServerCertificate=True"
dotnet test .\SensorIngestion.slnx --verbosity minimal
```

The integration test overrides the database name with `SensorIngestion_IntegrationTests` and deletes/recreates that dedicated database. Use a test SQL Server and an account permitted to create and drop databases. Do not point this variable at a production database.

The tests cover threshold and `Between` operators, out-of-order `SustainedAbove` evaluation, open and short episodes, cooldown behavior, ingestion validation and First Wins deduplication, aggregation buckets, and repository idempotency.

## Scope and trade-offs

This is a file-based batch processor for the supplied seed data. It intentionally does not include message brokers, background queues, Kubernetes, authentication, a UI, or rule CRUD endpoints.

The design separates domain rules, application orchestration, infrastructure concerns, and the API. Rule definitions are configuration loaded at startup rather than persisted or managed through an endpoint.

## AI assistance disclosure

AI tools were used as an assistant during design discussion, code drafting, and debugging. The implementation and submitted decisions remain the author's responsibility.

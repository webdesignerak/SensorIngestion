using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SensorIngestion.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261222211147_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SensorAlerts",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                RuleId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                RuleName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                DeviceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Metric = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                StartTsUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                EndTsUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                PeakValue = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SensorAlerts", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "SensorReadings",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                DeviceId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Metric = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                TimestampUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false),
                Value = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                Sequence = table.Column<int>(type: "int", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SensorReadings", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ReadingEvaluations",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SensorReadingId = table.Column<long>(type: "bigint", nullable: false),
                IsAcceptable = table.Column<bool>(type: "bit", nullable: false),
                EvaluatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ReadingEvaluations", x => x.Id);
                table.ForeignKey(
                    name: "FK_ReadingEvaluations_SensorReadings_SensorReadingId",
                    column: x => x.SensorReadingId,
                    principalTable: "SensorReadings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RuleViolations",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                SensorReadingId = table.Column<long>(type: "bigint", nullable: false),
                RuleId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                RuleName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Operator = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                ActualValue = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset(7)", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RuleViolations", x => x.Id);
                table.ForeignKey(
                    name: "FK_RuleViolations_SensorReadings_SensorReadingId",
                    column: x => x.SensorReadingId,
                    principalTable: "SensorReadings",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "UX_ReadingEvaluations_SensorReadingId",
            table: "ReadingEvaluations",
            column: "SensorReadingId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_RuleViolations_Reading_Rule",
            table: "RuleViolations",
            columns: new[] { "SensorReadingId", "RuleId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_SensorAlerts_Episode",
            table: "SensorAlerts",
            columns: new[] { "RuleId", "DeviceId", "Metric", "StartTsUtc" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "UX_SensorReadings_NaturalKey",
            table: "SensorReadings",
            columns: new[] { "DeviceId", "Metric", "TimestampUtc", "Sequence" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ReadingEvaluations");

        migrationBuilder.DropTable(
            name: "RuleViolations");

        migrationBuilder.DropTable(
            name: "SensorAlerts");

        migrationBuilder.DropTable(
            name: "SensorReadings");
    }
}

using Microsoft.AspNetCore.Mvc;
using SensorIngestion.Application.Aggregation;

namespace SensorIngestion.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class AggregationsController : ControllerBase
{
    private readonly ReadingAggregationService _service;

    public AggregationsController(
        ReadingAggregationService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyList<ReadingBucketAggregation>),
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<IReadOnlyList<ReadingBucketAggregation>>> Get(
        [FromQuery] string deviceId,
        [FromQuery] string metric,
        [FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to,
        [FromQuery] int bucketSeconds,
        CancellationToken cancellationToken)
    {
        try
        {
            var request = new ReadingAggregationQuery(
                deviceId,
                metric,
                from,
                to,
                bucketSeconds);

            var result = await _service.GetAsync(
                request,
                cancellationToken);

            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid aggregation request",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }
    }
}
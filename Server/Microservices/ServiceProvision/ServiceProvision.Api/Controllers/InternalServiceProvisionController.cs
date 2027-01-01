using Microsoft.AspNetCore.Mvc;
using ServiceProvision.Api.Models;
using ServiceProvision.Api.Services;

namespace ServiceProvision.Api.Controllers;

[ApiController]
[Route("api/internal/service-provision")]
public sealed class InternalServiceProvisionController : ControllerBase
{
    private readonly ISubdivisionServiceProvisionDocumentService _service;

    public InternalServiceProvisionController(
        ISubdivisionServiceProvisionDocumentService service)
    {
        _service = service;
    }

    [HttpGet("month-methods")]
    public async Task<ActionResult<IReadOnlyList<ServiceProvisionMonthDistributionMethodDto>>>
        GetMonthMethods(
            [FromQuery] int year,
            [FromQuery] int month,
            CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await _service.GetMonthDistributionMethodsAsync(
                year,
                month,
                cancellationToken));
        }
        catch (ArgumentException ex)
        {
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "Некорректный запрос", detail: ex.Message);
        }
    }
}

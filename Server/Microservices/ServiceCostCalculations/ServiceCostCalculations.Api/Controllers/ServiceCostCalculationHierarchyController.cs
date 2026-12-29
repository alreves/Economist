using Microsoft.AspNetCore.Mvc;
using ServiceCostCalculations.Api.Models;
using ServiceCostCalculations.Api.Services;

namespace ServiceCostCalculations.Api.Controllers;

[ApiController]
[Route("api/service-cost-calculation-documents")]
public sealed class ServiceCostCalculationHierarchyController : ControllerBase
{
    private readonly ServiceCostCalculationHierarchyService _service;

    public ServiceCostCalculationHierarchyController(
        ServiceCostCalculationHierarchyService service)
    {
        _service = service;
    }

    [HttpGet("{id:long}/hierarchy")]
    public async Task<ActionResult<ServiceCostCalculationHierarchyDto>> Get(
        ulong id,
        CancellationToken cancellationToken)
    {
        var hierarchy = await _service.GetAsync(id, cancellationToken);
        return hierarchy is null ? NotFound() : Ok(hierarchy);
    }
}

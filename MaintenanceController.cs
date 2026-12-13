using MaintenX.Api.Data;
using MaintenX.Api.Models;
using Microsoft.AspNetCore.Mvc;

namespace MaintenX.Api.Controllers;

[ApiController]
[Route("api")]
public class MaintenanceController(MaintenanceService service) : ControllerBase
{
    [HttpGet("machines")]
    public async Task<IActionResult> Machines() => Ok(await service.GetMachines());

    [HttpPost("machines")]
    public async Task<IActionResult> AddMachine(CreateMachineRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Location) || string.IsNullOrWhiteSpace(request.MachineType))
            return BadRequest("Name, location and machine type are required.");
        return Ok(new { machineId = await service.AddMachine(request) });
    }

    [HttpGet("readings")]
    public async Task<IActionResult> Readings([FromQuery] int? machineId) => Ok(await service.GetReadings(machineId));

    [HttpPost("readings")]
    public async Task<IActionResult> AddReading(CreateReadingRequest request)
    {
        try { return Ok(new { readingId = await service.AddReading(request) }); }
        catch (ArgumentException ex) { return BadRequest(ex.Message); }
    }

    [HttpGet("alerts")]
    public async Task<IActionResult> Alerts([FromQuery] bool activeOnly = false) => Ok(await service.GetAlerts(activeOnly));

    [HttpPut("alerts/{id:long}/resolve")]
    public async Task<IActionResult> Resolve(long id) =>
        await service.ResolveAlert(id) ? NoContent() : NotFound();

    [HttpGet("dashboard/summary")]
    public async Task<IActionResult> Summary() => Ok(await service.GetSummary());
}

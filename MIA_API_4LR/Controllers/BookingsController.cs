using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Bookings;
using MIA_API_4LR.Services;

namespace MIA_API_4LR.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _service;

    public BookingsController(IBookingService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BookingResponseDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<BookingResponseDto>> GetById(string id)
    {
        return (await _service.GetByIdAsync(id)).ToActionResult();
    }

    [HttpGet("statistics")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<BookingStatisticsDto>> GetStatistics(
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to)
    {
        return (await _service.GetStatisticsAsync(from, to)).ToActionResult();
    }

    [HttpGet("residents/{residentId}/summary")]
    public async Task<ActionResult<ResidentBookingSummaryDto>> GetResidentSummary(string residentId)
    {
        return (await _service.GetResidentSummaryAsync(residentId)).ToActionResult();
    }

    [HttpPost]
    public async Task<ActionResult<BookingResponseDto>> Create(CreateBookingDto dto)
    {
        var result = await _service.CreateAsync(dto);

        return result.ToActionResult(value =>
            CreatedAtAction(nameof(GetById), new { id = value.Id }, value));
    }

    [HttpPut("{id}/confirm")]
    public async Task<ActionResult<BookingConfirmationDto>> Confirm(string id)
    {
        return (await _service.ConfirmAsync(id)).ToActionResult();
    }

    [HttpPut("{id}/cancel")]
    public async Task<ActionResult<BookingCancellationDto>> Cancel(string id)
    {
        return (await _service.CancelAsync(id)).ToActionResult();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string id)
    {
        return (await _service.DeleteAsync(id)).ToActionResult(_ => NoContent());
    }
}

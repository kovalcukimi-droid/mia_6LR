using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Residents;
using MIA_API_4LR.Services;

namespace MIA_API_4LR.Controllers;

[ApiController]
[Route("api/residents")]
[Authorize]
public class ResidentsController : ControllerBase
{
    private readonly IResidentService _service;

    public ResidentsController(IResidentService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ResidentResponseDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ResidentResponseDto>> GetById(string id)
    {
        return (await _service.GetByIdAsync(id)).ToActionResult();
    }

    [HttpPost]
    public async Task<ActionResult<ResidentResponseDto>> Create(CreateResidentDto dto)
    {
        var result = await _service.CreateAsync(dto);

        return result.ToActionResult(value =>
            CreatedAtAction(nameof(GetById), new { id = value.Id }, value));
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ResidentResponseDto>> Update(string id, UpdateResidentDto dto)
    {
        return (await _service.UpdateAsync(id, dto)).ToActionResult();
    }

    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(string id)
    {
        return (await _service.DeleteAsync(id)).ToActionResult(_ => NoContent());
    }
}

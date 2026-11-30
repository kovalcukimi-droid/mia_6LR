using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Workspaces;
using MIA_API_4LR.Services;

namespace MIA_API_4LR.Controllers;

[ApiController]
[Route("api/workspaces")]
[Authorize]
public class WorkspacesController : ControllerBase
{
    private readonly IWorkspaceService _service;

    public WorkspacesController(IWorkspaceService service)
    {
        _service = service;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<WorkspaceResponseDto>>> GetAll()
    {
        return Ok(await _service.GetAllAsync());
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<WorkspaceResponseDto>> GetById(string id)
    {
        return (await _service.GetByIdAsync(id)).ToActionResult();
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<WorkspaceResponseDto>> Create(CreateWorkspaceDto dto)
    {
        var result = await _service.CreateAsync(dto);

        return result.ToActionResult(value =>
            CreatedAtAction(nameof(GetById), new { id = value.Id }, value));
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<WorkspaceResponseDto>> Update(string id, UpdateWorkspaceDto dto)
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

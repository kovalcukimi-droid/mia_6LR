using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Workspaces;

namespace MIA_API_4LR.Services;

public interface IWorkspaceService
{
    Task<IReadOnlyList<WorkspaceResponseDto>> GetAllAsync();

    Task<Result<WorkspaceResponseDto>> GetByIdAsync(string id);

    Task<Result<WorkspaceResponseDto>> CreateAsync(CreateWorkspaceDto dto);

    Task<Result<WorkspaceResponseDto>> UpdateAsync(string id, UpdateWorkspaceDto dto);

    Task<Result<bool>> DeleteAsync(string id);
}

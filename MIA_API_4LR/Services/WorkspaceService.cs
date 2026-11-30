using AutoMapper;
using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Workspaces;
using MIA_API_4LR.Models;
using MIA_API_4LR.Repositories;

namespace MIA_API_4LR.Services;

public class WorkspaceService : IWorkspaceService
{
    private readonly IWorkspaceRepository _repository;
    private readonly IMapper _mapper;

    public WorkspaceService(IWorkspaceRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<WorkspaceResponseDto>> GetAllAsync()
    {
        var workspaces = await _repository.GetAllAsync();
        return _mapper.Map<List<WorkspaceResponseDto>>(workspaces);
    }

    public async Task<Result<WorkspaceResponseDto>> GetByIdAsync(string id)
    {
        var workspace = await _repository.GetByIdAsync(id);

        return workspace is null
            ? Result<WorkspaceResponseDto>.Failure(ErrorType.NotFound, "Робочу зону не знайдено.")
            : Result<WorkspaceResponseDto>.Success(_mapper.Map<WorkspaceResponseDto>(workspace));
    }

    public async Task<Result<WorkspaceResponseDto>> CreateAsync(CreateWorkspaceDto dto)
    {
        var workspace = _mapper.Map<Workspace>(dto);
        await _repository.CreateAsync(workspace);

        return Result<WorkspaceResponseDto>.Success(_mapper.Map<WorkspaceResponseDto>(workspace));
    }

    public async Task<Result<WorkspaceResponseDto>> UpdateAsync(string id, UpdateWorkspaceDto dto)
    {
        var workspace = await _repository.GetByIdAsync(id);
        if (workspace is null)
        {
            return Result<WorkspaceResponseDto>.Failure(ErrorType.NotFound, "Робочу зону не знайдено.");
        }

        _mapper.Map(dto, workspace);

        if (!await _repository.UpdateAsync(workspace))
        {
            return Result<WorkspaceResponseDto>.Failure(ErrorType.NotFound, "Робочу зону не знайдено.");
        }

        return Result<WorkspaceResponseDto>.Success(_mapper.Map<WorkspaceResponseDto>(workspace));
    }

    public async Task<Result<bool>> DeleteAsync(string id)
    {
        var deleted = await _repository.DeleteAsync(id);

        return deleted
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(ErrorType.NotFound, "Робочу зону не знайдено.");
    }
}

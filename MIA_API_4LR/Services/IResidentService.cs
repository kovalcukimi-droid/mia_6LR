using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Residents;

namespace MIA_API_4LR.Services;

public interface IResidentService
{
    Task<IReadOnlyList<ResidentResponseDto>> GetAllAsync();

    Task<Result<ResidentResponseDto>> GetByIdAsync(string id);

    Task<Result<ResidentResponseDto>> CreateAsync(CreateResidentDto dto);

    Task<Result<ResidentResponseDto>> UpdateAsync(string id, UpdateResidentDto dto);

    Task<Result<bool>> DeleteAsync(string id);
}

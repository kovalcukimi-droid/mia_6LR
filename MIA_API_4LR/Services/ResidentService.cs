using AutoMapper;
using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Residents;
using MIA_API_4LR.Models;
using MIA_API_4LR.Repositories;

namespace MIA_API_4LR.Services;

public class ResidentService : IResidentService
{
    private readonly IResidentRepository _repository;
    private readonly IMapper _mapper;

    public ResidentService(IResidentRepository repository, IMapper mapper)
    {
        _repository = repository;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<ResidentResponseDto>> GetAllAsync()
    {
        var residents = await _repository.GetAllAsync();
        return _mapper.Map<List<ResidentResponseDto>>(residents);
    }

    public async Task<Result<ResidentResponseDto>> GetByIdAsync(string id)
    {
        var resident = await _repository.GetByIdAsync(id);

        return resident is null
            ? Result<ResidentResponseDto>.Failure(ErrorType.NotFound, "Резидента не знайдено.")
            : Result<ResidentResponseDto>.Success(_mapper.Map<ResidentResponseDto>(resident));
    }

    public async Task<Result<ResidentResponseDto>> CreateAsync(CreateResidentDto dto)
    {
        var resident = _mapper.Map<Resident>(dto);
        await _repository.CreateAsync(resident);

        return Result<ResidentResponseDto>.Success(_mapper.Map<ResidentResponseDto>(resident));
    }

    public async Task<Result<ResidentResponseDto>> UpdateAsync(string id, UpdateResidentDto dto)
    {
        var resident = await _repository.GetByIdAsync(id);
        if (resident is null)
        {
            return Result<ResidentResponseDto>.Failure(ErrorType.NotFound, "Резидента не знайдено.");
        }

        _mapper.Map(dto, resident);

        if (!await _repository.UpdateAsync(resident))
        {
            return Result<ResidentResponseDto>.Failure(ErrorType.NotFound, "Резидента не знайдено.");
        }

        return Result<ResidentResponseDto>.Success(_mapper.Map<ResidentResponseDto>(resident));
    }

    public async Task<Result<bool>> DeleteAsync(string id)
    {
        var deleted = await _repository.DeleteAsync(id);

        return deleted
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(ErrorType.NotFound, "Резидента не знайдено.");
    }
}

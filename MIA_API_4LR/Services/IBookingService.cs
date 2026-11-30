using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Bookings;

namespace MIA_API_4LR.Services;

public interface IBookingService
{
    Task<IReadOnlyList<BookingResponseDto>> GetAllAsync();

    Task<Result<BookingResponseDto>> GetByIdAsync(string id);

    Task<Result<BookingResponseDto>> CreateAsync(CreateBookingDto dto);

    Task<Result<BookingConfirmationDto>> ConfirmAsync(string id);

    Task<Result<BookingCancellationDto>> CancelAsync(string id);

    Task<Result<bool>> DeleteAsync(string id);

    Task<Result<BookingStatisticsDto>> GetStatisticsAsync(DateTime? from = null, DateTime? to = null);

    Task<Result<ResidentBookingSummaryDto>> GetResidentSummaryAsync(string residentId);
}

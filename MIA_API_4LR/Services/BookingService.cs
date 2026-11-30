using AutoMapper;
using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Bookings;
using MIA_API_4LR.Models;
using MIA_API_4LR.Repositories;

namespace MIA_API_4LR.Services;

public class BookingService : IBookingService
{
    private const int PaymentWindowMinutes = 15;
    private const decimal CleaningFee = 200m;
    private const int CleaningFeeGuestThreshold = 6;
    private const decimal LongStayDiscount = 0.20m;
    private const int LongStayHoursThreshold = 8;
    private const decimal LateCancellationPenaltyRate = 0.50m;
    private const int FreeCancellationHours = 24;

    private readonly IBookingRepository _bookingRepository;
    private readonly IResidentRepository _residentRepository;
    private readonly IWorkspaceRepository _workspaceRepository;
    private readonly IMapper _mapper;

    public BookingService(
        IBookingRepository bookingRepository,
        IResidentRepository residentRepository,
        IWorkspaceRepository workspaceRepository,
        IMapper mapper)
    {
        _bookingRepository = bookingRepository;
        _residentRepository = residentRepository;
        _workspaceRepository = workspaceRepository;
        _mapper = mapper;
    }

    public async Task<IReadOnlyList<BookingResponseDto>> GetAllAsync()
    {
        var bookings = await _bookingRepository.GetAllAsync();
        return _mapper.Map<List<BookingResponseDto>>(bookings);
    }

    public async Task<Result<BookingResponseDto>> GetByIdAsync(string id)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);

        return booking is null
            ? Result<BookingResponseDto>.Failure(ErrorType.NotFound, "Бронювання не знайдено.")
            : Result<BookingResponseDto>.Success(_mapper.Map<BookingResponseDto>(booking));
    }

    public async Task<Result<BookingResponseDto>> CreateAsync(CreateBookingDto dto)
    {
        var resident = await _residentRepository.GetByIdAsync(dto.ResidentId);
        if (resident is null)
        {
            return Result<BookingResponseDto>.Failure(
                ErrorType.NotFound, "Резидента з вказаним ID не знайдено.");
        }

        var workspace = await _workspaceRepository.GetByIdAsync(dto.WorkspaceId);
        if (workspace is null)
        {
            return Result<BookingResponseDto>.Failure(
                ErrorType.NotFound, "Робочу зону з вказаним ID не знайдено.");
        }

        if (!workspace.IsActive)
        {
            return Result<BookingResponseDto>.Failure(
                ErrorType.Conflict, "Робоча зона недоступна для бронювання (IsActive = false).");
        }

        var now = DateTime.UtcNow;
        var start = ToUtc(dto.StartTime);

        if (start <= now)
        {
            return Result<BookingResponseDto>.Failure(
                ErrorType.Validation, "Час початку має бути в майбутньому.");
        }

        if (dto.DurationMinutes < 60 || dto.DurationMinutes % 30 != 0)
        {
            return Result<BookingResponseDto>.Failure(
                ErrorType.Validation, "Тривалість має бути не менше 60 хвилин і кратною 30 хвилинам.");
        }

        if (dto.NumberOfGuests < 1)
        {
            return Result<BookingResponseDto>.Failure(
                ErrorType.Validation, "Кількість учасників має бути більшою за 0.");
        }

        if (dto.NumberOfGuests > workspace.MaxCapacity)
        {
            return Result<BookingResponseDto>.Failure(
                ErrorType.Validation,
                $"Кількість учасників ({dto.NumberOfGuests}) перевищує місткість зони ({workspace.MaxCapacity}).");
        }

        var end = start.AddMinutes(dto.DurationMinutes);
        var hasOverlap = await _bookingRepository.HasOverlappingBookingAsync(workspace.Id, start, end);
        if (hasOverlap)
        {
            return Result<BookingResponseDto>.Failure(
                ErrorType.Conflict, "Обраний інтервал часу вже зайнятий іншим бронюванням.");
        }

        var booking = _mapper.Map<Booking>(dto);
        booking.StartTime = start;
        booking.Status = BookingStatus.Pending;
        booking.CreatedAt = now;
        booking.PaymentDeadline = now.AddMinutes(PaymentWindowMinutes);
        booking.FinalPrice = 0m;
        booking.RefundAmount = 0m;

        await _bookingRepository.CreateAsync(booking);

        return Result<BookingResponseDto>.Success(_mapper.Map<BookingResponseDto>(booking));
    }

    public async Task<Result<BookingConfirmationDto>> ConfirmAsync(string id)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking is null)
        {
            return Result<BookingConfirmationDto>.Failure(ErrorType.NotFound, "Бронювання не знайдено.");
        }

        if (booking.Status != BookingStatus.Pending)
        {
            return Result<BookingConfirmationDto>.Failure(
                ErrorType.Conflict, "Підтвердити можна лише бронювання у статусі Pending.");
        }

        var now = DateTime.UtcNow;

        if (booking.PaymentDeadline is null || booking.PaymentDeadline <= now)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.CancelledAt = now;
            booking.PaymentDeadline = null;
            await _bookingRepository.UpdateAsync(booking);

            return Result<BookingConfirmationDto>.Failure(
                ErrorType.Conflict, "Час на оплату (15 хвилин) вичерпано. Бронювання скасовано.");
        }

        var resident = await _residentRepository.GetByIdAsync(booking.ResidentId);
        if (resident is null)
        {
            return Result<BookingConfirmationDto>.Failure(ErrorType.NotFound, "Резидента не знайдено.");
        }

        var workspace = await _workspaceRepository.GetByIdAsync(booking.WorkspaceId);
        if (workspace is null)
        {
            return Result<BookingConfirmationDto>.Failure(ErrorType.NotFound, "Робочу зону не знайдено.");
        }

        var hours = booking.DurationMinutes / 60m;
        var rentalPrice = hours * workspace.HourlyRate;

        var discountApplied = hours >= LongStayHoursThreshold || resident.IsPremium;
        var discountAmount = discountApplied
            ? Round(rentalPrice * LongStayDiscount)
            : 0m;

        var priceAfterDiscount = rentalPrice - discountAmount;

        var cleaningFee = workspace.Type == WorkspaceType.MeetingRoom &&
                          booking.NumberOfGuests > CleaningFeeGuestThreshold
            ? CleaningFee
            : 0m;

        var finalPrice = Round(priceAfterDiscount + cleaningFee);

        booking.FinalPrice = finalPrice;
        booking.Status = BookingStatus.Confirmed;
        booking.ConfirmedAt = now;
        booking.PaymentDeadline = null;
        await _bookingRepository.UpdateAsync(booking);

        return Result<BookingConfirmationDto>.Success(new BookingConfirmationDto
        {
            BookingId = booking.Id,
            RentalPrice = Round(rentalPrice),
            DiscountAmount = discountAmount,
            CleaningFee = cleaningFee,
            FinalPrice = finalPrice,
            DiscountApplied = discountApplied,
            Status = booking.Status,
            Message = "Бронювання підтверджено, часовий інтервал закріплено за клієнтом."
        });
    }

    public async Task<Result<BookingCancellationDto>> CancelAsync(string id)
    {
        var booking = await _bookingRepository.GetByIdAsync(id);
        if (booking is null)
        {
            return Result<BookingCancellationDto>.Failure(ErrorType.NotFound, "Бронювання не знайдено.");
        }

        if (booking.Status != BookingStatus.Confirmed)
        {
            return Result<BookingCancellationDto>.Failure(
                ErrorType.Conflict, "Скасувати можна лише бронювання у статусі Confirmed.");
        }

        var now = DateTime.UtcNow;
        var hoursUntilStart = (booking.StartTime - now).TotalHours;

        decimal penalty;
        decimal refund;

        if (hoursUntilStart > FreeCancellationHours)
        {
            penalty = 0m;
            refund = booking.FinalPrice;
        }
        else
        {
            penalty = Round(booking.FinalPrice * LateCancellationPenaltyRate);
            refund = booking.FinalPrice - penalty;
        }

        booking.RefundAmount = refund;
        booking.Status = BookingStatus.Cancelled;
        booking.CancelledAt = now;
        await _bookingRepository.UpdateAsync(booking);

        return Result<BookingCancellationDto>.Success(new BookingCancellationDto
        {
            BookingId = booking.Id,
            PaidAmount = booking.FinalPrice,
            Penalty = penalty,
            RefundAmount = refund,
            Status = booking.Status,
            Message = hoursUntilStart > FreeCancellationHours
                ? "Бронювання скасовано. Повертається 100% сплаченої суми."
                : "Бронювання скасовано. Утримано штраф 50%, часовий слот звільнено."
        });
    }

    public async Task<Result<bool>> DeleteAsync(string id)
    {
        var deleted = await _bookingRepository.DeleteAsync(id);

        return deleted
            ? Result<bool>.Success(true)
            : Result<bool>.Failure(ErrorType.NotFound, "Бронювання не знайдено.");
    }

    public async Task<Result<BookingStatisticsDto>> GetStatisticsAsync(
        DateTime? from = null,
        DateTime? to = null)
    {
        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            return Result<BookingStatisticsDto>.Failure(
                ErrorType.Validation, "Початок періоду не може бути пізніше за його кінець.");
        }

        var bookings = await _bookingRepository.GetAllAsync();

        var filtered = bookings
            .Where(b => !from.HasValue || b.StartTime >= from.Value)
            .Where(b => !to.HasValue || b.StartTime <= to.Value)
            .ToList();

        var confirmed = filtered.Where(b => b.Status == BookingStatus.Confirmed).ToList();

        var workspaces = filtered
            .GroupBy(b => b.WorkspaceId)
            .Select(group => new WorkspaceUsageDto
            {
                WorkspaceId = group.Key,
                BookingsCount = group.Count(),
                Revenue = Round(group.Sum(b => b.FinalPrice))
            })
            .OrderByDescending(w => w.BookingsCount)
            .ThenByDescending(w => w.Revenue)
            .ToList();

        var topWorkspace = workspaces.FirstOrDefault();

        var statistics = new BookingStatisticsDto
        {
            TotalBookings = filtered.Count,
            PendingCount = filtered.Count(b => b.Status == BookingStatus.Pending),
            ConfirmedCount = confirmed.Count,
            CancelledCount = filtered.Count(b => b.Status == BookingStatus.Cancelled),
            ConfirmedRevenue = Round(confirmed.Sum(b => b.FinalPrice)),
            AverageConfirmedPrice = confirmed.Count == 0
                ? 0m
                : Round(confirmed.Average(b => b.FinalPrice)),
            AverageDurationMinutes = filtered.Count == 0
                ? 0d
                : Math.Round(filtered.Average(b => (double)b.DurationMinutes), 2),
            CancellationRatePercent = filtered.Count == 0
                ? 0d
                : Math.Round(filtered.Count(b => b.Status == BookingStatus.Cancelled) * 100d / filtered.Count, 2),
            TopWorkspaceId = topWorkspace?.WorkspaceId,
            TopWorkspaceBookings = topWorkspace?.BookingsCount ?? 0,
            PeriodFrom = from,
            PeriodTo = to,
            Workspaces = workspaces
        };

        return Result<BookingStatisticsDto>.Success(statistics);
    }

    public async Task<Result<ResidentBookingSummaryDto>> GetResidentSummaryAsync(string residentId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(residentId);

        var resident = await _residentRepository.GetByIdAsync(residentId);
        if (resident is null)
        {
            return Result<ResidentBookingSummaryDto>.Failure(
                ErrorType.NotFound, "Резидента з вказаним ID не знайдено.");
        }

        var bookings = await _bookingRepository.GetAllAsync();

        var residentBookings = bookings
            .Where(b => b.ResidentId == residentId)
            .ToList();

        var confirmed = residentBookings
            .Where(b => b.Status == BookingStatus.Confirmed)
            .ToList();

        var favoriteWorkspaceId = residentBookings
            .GroupBy(b => b.WorkspaceId)
            .OrderByDescending(group => group.Count())
            .ThenBy(group => group.Key)
            .Select(group => group.Key)
            .FirstOrDefault();

        var summary = new ResidentBookingSummaryDto
        {
            ResidentId = resident.Id,
            ResidentName = resident.Name,
            TotalBookings = residentBookings.Count,
            ConfirmedBookings = confirmed.Count,
            CancelledBookings = residentBookings.Count(b => b.Status == BookingStatus.Cancelled),
            TotalSpent = Round(confirmed.Sum(b => b.FinalPrice)),
            TotalRefunded = Round(residentBookings.Sum(b => b.RefundAmount)),
            AverageDurationMinutes = residentBookings.Count == 0
                ? 0d
                : Math.Round(residentBookings.Average(b => (double)b.DurationMinutes), 2),
            LastBookingStart = residentBookings.Count == 0
                ? null
                : residentBookings.Max(b => b.StartTime),
            FavoriteWorkspaceId = favoriteWorkspaceId
        };

        return Result<ResidentBookingSummaryDto>.Success(summary);
    }

    private static decimal Round(decimal value) =>
        decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}

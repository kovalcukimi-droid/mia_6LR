using System.ComponentModel.DataAnnotations;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.DTOs.Bookings;

public class CreateBookingDto
{
    [Required(ErrorMessage = "ResidentId обов'язковий.")]
    public string ResidentId { get; set; } = string.Empty;

    [Required(ErrorMessage = "WorkspaceId обов'язковий.")]
    public string WorkspaceId { get; set; } = string.Empty;

    [Required(ErrorMessage = "Час початку обов'язковий.")]
    public DateTime StartTime { get; set; }

    [Range(60, 1440, ErrorMessage = "Тривалість має бути від 60 до 1440 хвилин.")]
    public int DurationMinutes { get; set; }

    [Range(1, 100, ErrorMessage = "Кількість учасників має бути від 1 до 100.")]
    public int NumberOfGuests { get; set; }
}

public class BookingResponseDto
{
    public string Id { get; set; } = string.Empty;
    public string ResidentId { get; set; } = string.Empty;
    public string WorkspaceId { get; set; } = string.Empty;
    public DateTime StartTime { get; set; }
    public DateTime EndTime { get; set; }
    public int DurationMinutes { get; set; }
    public int NumberOfGuests { get; set; }
    public BookingStatus Status { get; set; }
    public decimal FinalPrice { get; set; }
    public decimal RefundAmount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaymentDeadline { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime? CancelledAt { get; set; }
}

public class BookingConfirmationDto
{
    public string BookingId { get; set; } = string.Empty;
    public decimal RentalPrice { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal CleaningFee { get; set; }
    public decimal FinalPrice { get; set; }
    public bool DiscountApplied { get; set; }
    public BookingStatus Status { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class BookingCancellationDto
{
    public string BookingId { get; set; } = string.Empty;
    public decimal PaidAmount { get; set; }
    public decimal Penalty { get; set; }
    public decimal RefundAmount { get; set; }
    public BookingStatus Status { get; set; }
    public string Message { get; set; } = string.Empty;
}

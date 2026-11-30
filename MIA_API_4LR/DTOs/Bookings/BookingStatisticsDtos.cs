namespace MIA_API_4LR.DTOs.Bookings;

public class BookingStatisticsDto
{
    public int TotalBookings { get; set; }

    public int PendingCount { get; set; }

    public int ConfirmedCount { get; set; }

    public int CancelledCount { get; set; }

    public decimal ConfirmedRevenue { get; set; }

    public decimal AverageConfirmedPrice { get; set; }

    public double AverageDurationMinutes { get; set; }

    public double CancellationRatePercent { get; set; }

    public string? TopWorkspaceId { get; set; }

    public int TopWorkspaceBookings { get; set; }

    public DateTime? PeriodFrom { get; set; }

    public DateTime? PeriodTo { get; set; }

    public IReadOnlyList<WorkspaceUsageDto> Workspaces { get; set; } = Array.Empty<WorkspaceUsageDto>();
}

public class WorkspaceUsageDto
{
    public string WorkspaceId { get; set; } = string.Empty;

    public int BookingsCount { get; set; }

    public decimal Revenue { get; set; }
}

public class ResidentBookingSummaryDto
{
    public string ResidentId { get; set; } = string.Empty;

    public string ResidentName { get; set; } = string.Empty;

    public int TotalBookings { get; set; }

    public int ConfirmedBookings { get; set; }

    public int CancelledBookings { get; set; }

    public decimal TotalSpent { get; set; }

    public decimal TotalRefunded { get; set; }

    public double AverageDurationMinutes { get; set; }

    public DateTime? LastBookingStart { get; set; }

    public string? FavoriteWorkspaceId { get; set; }
}

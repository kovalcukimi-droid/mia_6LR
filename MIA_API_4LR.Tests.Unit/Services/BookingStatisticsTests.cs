using Moq;
using MIA_API_4LR.Common;
using MIA_API_4LR.Models;
using MIA_API_4LR.Tests.Unit.Infrastructure;

namespace MIA_API_4LR.Tests.Unit.Services;

public class BookingStatisticsTests : BookingServiceTestBase
{
    [Fact]
    public async Task GetStatisticsAsync_WithMixedBookings_AggregatesCountsAndRevenue()
    {
        var bookings = new List<Booking>
        {
            TestData.Booking(workspaceId: "w1", status: BookingStatus.Confirmed, finalPrice: 1000m, durationMinutes: 120),
            TestData.Booking(workspaceId: "w1", status: BookingStatus.Confirmed, finalPrice: 500m, durationMinutes: 60),
            TestData.Booking(workspaceId: "w2", status: BookingStatus.Pending, finalPrice: 0m, durationMinutes: 90),
            TestData.Booking(workspaceId: "w3", status: BookingStatus.Cancelled, finalPrice: 700m, durationMinutes: 120)
        };

        BookingRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(bookings);

        var result = await Service.GetStatisticsAsync();

        Assert.True(result.IsSuccess);
        var statistics = result.Value!;
        Assert.Equal(4, statistics.TotalBookings);
        Assert.Equal(1, statistics.PendingCount);
        Assert.Equal(2, statistics.ConfirmedCount);
        Assert.Equal(1, statistics.CancelledCount);
        Assert.Equal(1500m, statistics.ConfirmedRevenue);
        Assert.Equal(750m, statistics.AverageConfirmedPrice);
        Assert.Equal(97.5, statistics.AverageDurationMinutes);
        Assert.Equal(25.0, statistics.CancellationRatePercent);
        Assert.Equal("w1", statistics.TopWorkspaceId);
        Assert.Equal(2, statistics.TopWorkspaceBookings);
        Assert.Equal(3, statistics.Workspaces.Count);
        Assert.Equal("w1", statistics.Workspaces[0].WorkspaceId);
        Assert.Equal(1500m, statistics.Workspaces[0].Revenue);
        Assert.Equal("w3", statistics.Workspaces[1].WorkspaceId);
        Assert.Equal("w2", statistics.Workspaces[2].WorkspaceId);
        BookingRepository.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetStatisticsAsync_WithEmptyCollection_ReturnsZeroedStatistics()
    {
        BookingRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(Array.Empty<Booking>());

        var result = await Service.GetStatisticsAsync();

        Assert.True(result.IsSuccess);
        var statistics = result.Value!;
        Assert.Equal(0, statistics.TotalBookings);
        Assert.Equal(0m, statistics.ConfirmedRevenue);
        Assert.Equal(0m, statistics.AverageConfirmedPrice);
        Assert.Equal(0d, statistics.AverageDurationMinutes);
        Assert.Equal(0d, statistics.CancellationRatePercent);
        Assert.Null(statistics.TopWorkspaceId);
        Assert.Empty(statistics.Workspaces);
    }

    [Fact]
    public async Task GetStatisticsAsync_WithReversedPeriod_ReturnsValidationWithoutQueryingRepository()
    {
        var from = DateTime.UtcNow.AddDays(10);
        var to = DateTime.UtcNow.AddDays(1);

        var result = await Service.GetStatisticsAsync(from, to);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("Початок періоду", result.Error);
        BookingRepository.Verify(r => r.GetAllAsync(), Times.Never);
    }

    [Fact]
    public async Task GetStatisticsAsync_WithPeriod_ReturnsOnlyBookingsInsidePeriod()
    {
        var now = DateTime.UtcNow;
        var bookings = new List<Booking>
        {
            TestData.Booking(workspaceId: "w1", startTime: now.AddDays(2), status: BookingStatus.Confirmed, finalPrice: 300m),
            TestData.Booking(workspaceId: "w1", startTime: now.AddDays(3), status: BookingStatus.Pending),
            TestData.Booking(workspaceId: "w1", startTime: now.AddDays(20), status: BookingStatus.Confirmed, finalPrice: 900m)
        };

        BookingRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(bookings);

        var result = await Service.GetStatisticsAsync(now.AddDays(1), now.AddDays(10));

        var statistics = result.Value!;
        Assert.Equal(2, statistics.TotalBookings);
        Assert.Equal(300m, statistics.ConfirmedRevenue);
        Assert.Equal(now.AddDays(1), statistics.PeriodFrom);
        Assert.Equal(now.AddDays(10), statistics.PeriodTo);
    }

    [Fact]
    public async Task GetResidentSummaryAsync_WithExistingResident_AggregatesSpending()
    {
        var now = DateTime.UtcNow;
        var resident = TestData.Resident(name: "Олена Петренко");
        var bookings = new List<Booking>
        {
            TestData.Booking(resident.Id, "w1", now.AddDays(2), 120, status: BookingStatus.Confirmed, finalPrice: 1000m),
            TestData.Booking(resident.Id, "w1", now.AddDays(3), 60, status: BookingStatus.Confirmed, finalPrice: 500m),
            TestData.Booking(resident.Id, "w1", now.AddDays(1), 120, status: BookingStatus.Cancelled, finalPrice: 700m, refundAmount: 700m),
            TestData.Booking(resident.Id, "w2", now.AddDays(4), 90, status: BookingStatus.Pending),
            TestData.Booking("other-resident", "w1", now.AddDays(5), 480, status: BookingStatus.Confirmed, finalPrice: 9999m)
        };

        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        BookingRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(bookings);

        var result = await Service.GetResidentSummaryAsync(resident.Id);

        Assert.True(result.IsSuccess);
        var summary = result.Value!;
        Assert.Equal(resident.Id, summary.ResidentId);
        Assert.Equal("Олена Петренко", summary.ResidentName);
        Assert.Equal(4, summary.TotalBookings);
        Assert.Equal(2, summary.ConfirmedBookings);
        Assert.Equal(1, summary.CancelledBookings);
        Assert.Equal(1500m, summary.TotalSpent);
        Assert.Equal(700m, summary.TotalRefunded);
        Assert.Equal(97.5, summary.AverageDurationMinutes);
        Assert.Equal("w1", summary.FavoriteWorkspaceId);
        Assert.Equal(now.AddDays(4), summary.LastBookingStart);
        BookingRepository.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetResidentSummaryAsync_WithResidentWithoutBookings_ReturnsEmptySummary()
    {
        var resident = TestData.Resident();

        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        BookingRepository.Setup(r => r.GetAllAsync()).ReturnsAsync(Array.Empty<Booking>());

        var result = await Service.GetResidentSummaryAsync(resident.Id);

        var summary = result.Value!;
        Assert.True(result.IsSuccess);
        Assert.Equal(0, summary.TotalBookings);
        Assert.Equal(0m, summary.TotalSpent);
        Assert.Equal(0d, summary.AverageDurationMinutes);
        Assert.Null(summary.LastBookingStart);
        Assert.Null(summary.FavoriteWorkspaceId);
    }

    [Fact]
    public async Task GetResidentSummaryAsync_WithUnknownResident_ReturnsNotFound()
    {
        ResidentRepository
            .Setup(r => r.GetByIdAsync("missing-resident"))
            .ReturnsAsync((Resident?)null);

        var result = await Service.GetResidentSummaryAsync("missing-resident");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Contains("Резидента", result.Error);
        BookingRepository.Verify(r => r.GetAllAsync(), Times.Never);
    }

    [Fact]
    public async Task GetResidentSummaryAsync_WithNullId_ThrowsArgumentNullException()
    {
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => Service.GetResidentSummaryAsync(null!));

        Assert.Equal("residentId", exception.ParamName);
        ResidentRepository.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task GetResidentSummaryAsync_WithEmptyId_ThrowsArgumentException(string residentId)
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () => Service.GetResidentSummaryAsync(residentId));

        ResidentRepository.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }
}

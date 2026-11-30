using Moq;
using MIA_API_4LR.Common;
using MIA_API_4LR.Models;
using MIA_API_4LR.Tests.Unit.Infrastructure;

namespace MIA_API_4LR.Tests.Unit.Services;

public class CancelBookingTests : BookingServiceTestBase
{
    [Fact]
    public async Task CancelAsync_MoreThanDayBeforeStart_RefundsFullAmount()
    {
        var booking = TestData.Booking(
            startTime: DateTime.UtcNow.AddHours(48),
            status: BookingStatus.Confirmed,
            finalPrice: 1000m);

        SetupBooking(booking);
        BookingRepository.Setup(r => r.UpdateAsync(booking)).ReturnsAsync(true);

        var result = await Service.CancelAsync(booking.Id);

        Assert.True(result.IsSuccess);
        var cancellation = result.Value!;
        Assert.Equal(1000m, cancellation.PaidAmount);
        Assert.Equal(0m, cancellation.Penalty);
        Assert.Equal(1000m, cancellation.RefundAmount);
        Assert.Equal(BookingStatus.Cancelled, cancellation.Status);
        Assert.Contains("100%", cancellation.Message);

        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.Equal(1000m, booking.RefundAmount);
        Assert.NotNull(booking.CancelledAt);
        BookingRepository.Verify(r => r.UpdateAsync(booking), Times.Once);
    }

    [Fact]
    public async Task CancelAsync_LessThanDayBeforeStart_WithholdsHalfPenalty()
    {
        var booking = TestData.Booking(
            startTime: DateTime.UtcNow.AddHours(2),
            status: BookingStatus.Confirmed,
            finalPrice: 1000m);

        SetupBooking(booking);
        BookingRepository.Setup(r => r.UpdateAsync(booking)).ReturnsAsync(true);

        var result = await Service.CancelAsync(booking.Id);

        var cancellation = result.Value!;
        Assert.True(result.IsSuccess);
        Assert.Equal(500m, cancellation.Penalty);
        Assert.Equal(500m, cancellation.RefundAmount);
        Assert.Equal(500m, booking.RefundAmount);
        Assert.Contains("50%", cancellation.Message);
    }

    [Fact]
    public async Task CancelAsync_ExactlyDayBeforeStart_AppliesPenalty()
    {
        var booking = TestData.Booking(
            startTime: DateTime.UtcNow.AddHours(24),
            status: BookingStatus.Confirmed,
            finalPrice: 200m);

        SetupBooking(booking);
        BookingRepository.Setup(r => r.UpdateAsync(booking)).ReturnsAsync(true);

        var result = await Service.CancelAsync(booking.Id);

        var cancellation = result.Value!;
        Assert.Equal(100m, cancellation.Penalty);
        Assert.Equal(100m, cancellation.RefundAmount);
    }

    [Fact]
    public async Task CancelAsync_WhenBookingIsPending_ReturnsConflict()
    {
        var booking = TestData.Booking(
            startTime: DateTime.UtcNow.AddDays(3),
            status: BookingStatus.Pending);

        SetupBooking(booking);

        var result = await Service.CancelAsync(booking.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("Confirmed", result.Error);
        BookingRepository.Verify(r => r.UpdateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task CancelAsync_WhenBookingDoesNotExist_ReturnsNotFound()
    {
        BookingRepository
            .Setup(r => r.GetByIdAsync("missing-booking"))
            .ReturnsAsync((Booking?)null);

        var result = await Service.CancelAsync("missing-booking");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Null(result.Value);
    }

    private void SetupBooking(Booking booking) =>
        BookingRepository.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);
}

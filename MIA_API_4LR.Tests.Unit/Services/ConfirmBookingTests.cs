using Moq;
using MIA_API_4LR.Common;
using MIA_API_4LR.Models;
using MIA_API_4LR.Tests.Unit.Infrastructure;

namespace MIA_API_4LR.Tests.Unit.Services;

public class ConfirmBookingTests : BookingServiceTestBase
{
    [Fact]
    public async Task ConfirmAsync_WithPendingBooking_CalculatesPriceAndConfirms()
    {
        var resident = TestData.Resident();
        var workspace = TestData.Workspace(hourlyRate: 120m);
        var booking = TestData.Booking(
            resident.Id,
            workspace.Id,
            durationMinutes: 240,
            numberOfGuests: 2,
            paymentDeadline: DateTime.UtcNow.AddMinutes(10));

        SetupBooking(booking);
        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);
        BookingRepository.Setup(r => r.UpdateAsync(booking)).ReturnsAsync(true);

        var result = await Service.ConfirmAsync(booking.Id);

        Assert.True(result.IsSuccess);
        var confirmation = result.Value!;
        Assert.Equal(480m, confirmation.RentalPrice);
        Assert.Equal(0m, confirmation.DiscountAmount);
        Assert.Equal(0m, confirmation.CleaningFee);
        Assert.Equal(480m, confirmation.FinalPrice);
        Assert.False(confirmation.DiscountApplied);
        Assert.Equal(BookingStatus.Confirmed, confirmation.Status);

        Assert.Equal(BookingStatus.Confirmed, booking.Status);
        Assert.Equal(480m, booking.FinalPrice);
        Assert.NotNull(booking.ConfirmedAt);
        Assert.Null(booking.PaymentDeadline);
        BookingRepository.Verify(r => r.UpdateAsync(booking), Times.Once);
    }

    [Fact]
    public async Task ConfirmAsync_WithLongStay_AppliesTwentyPercentDiscount()
    {
        var resident = TestData.Resident();
        var workspace = TestData.Workspace(hourlyRate: 100m);
        var booking = TestData.Booking(
            resident.Id,
            workspace.Id,
            durationMinutes: 480,
            paymentDeadline: DateTime.UtcNow.AddMinutes(5));

        SetupBooking(booking);
        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);
        BookingRepository.Setup(r => r.UpdateAsync(booking)).ReturnsAsync(true);

        var result = await Service.ConfirmAsync(booking.Id);

        var confirmation = result.Value!;
        Assert.True(result.IsSuccess);
        Assert.Equal(800m, confirmation.RentalPrice);
        Assert.Equal(160m, confirmation.DiscountAmount);
        Assert.Equal(640m, confirmation.FinalPrice);
        Assert.True(confirmation.DiscountApplied);
    }

    [Fact]
    public async Task ConfirmAsync_WithPremiumResident_AppliesDiscount()
    {
        var resident = TestData.Resident(isPremium: true);
        var workspace = TestData.Workspace(hourlyRate: 500m);
        var booking = TestData.Booking(
            resident.Id,
            workspace.Id,
            durationMinutes: 120,
            paymentDeadline: DateTime.UtcNow.AddMinutes(5));

        SetupBooking(booking);
        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);
        BookingRepository.Setup(r => r.UpdateAsync(booking)).ReturnsAsync(true);

        var result = await Service.ConfirmAsync(booking.Id);

        var confirmation = result.Value!;
        Assert.Equal(1000m, confirmation.RentalPrice);
        Assert.Equal(200m, confirmation.DiscountAmount);
        Assert.Equal(800m, confirmation.FinalPrice);
        Assert.True(confirmation.DiscountApplied);
    }

    [Fact]
    public async Task ConfirmAsync_WithMeetingRoomAndManyGuests_AddsCleaningFee()
    {
        var resident = TestData.Resident();
        var workspace = TestData.Workspace(
            type: WorkspaceType.MeetingRoom, maxCapacity: 10, hourlyRate: 500m);
        var booking = TestData.Booking(
            resident.Id,
            workspace.Id,
            durationMinutes: 480,
            numberOfGuests: 7,
            paymentDeadline: DateTime.UtcNow.AddMinutes(5));

        SetupBooking(booking);
        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);
        BookingRepository.Setup(r => r.UpdateAsync(booking)).ReturnsAsync(true);

        var result = await Service.ConfirmAsync(booking.Id);

        var confirmation = result.Value!;
        Assert.Equal(4000m, confirmation.RentalPrice);
        Assert.Equal(800m, confirmation.DiscountAmount);
        Assert.Equal(200m, confirmation.CleaningFee);
        Assert.Equal(3400m, confirmation.FinalPrice);
    }

    [Fact]
    public async Task ConfirmAsync_WhenPaymentWindowExpired_CancelsBookingAndReturnsConflict()
    {
        var booking = TestData.Booking(paymentDeadline: DateTime.UtcNow.AddMinutes(-1));

        SetupBooking(booking);
        BookingRepository.Setup(r => r.UpdateAsync(booking)).ReturnsAsync(true);

        var result = await Service.ConfirmAsync(booking.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("вичерпано", result.Error);
        Assert.Equal(BookingStatus.Cancelled, booking.Status);
        Assert.NotNull(booking.CancelledAt);
        BookingRepository.Verify(r => r.UpdateAsync(booking), Times.Once);
        ResidentRepository.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmAsync_WhenBookingIsNotPending_ReturnsConflict()
    {
        var booking = TestData.Booking(
            status: BookingStatus.Confirmed,
            finalPrice: 500m,
            paymentDeadline: DateTime.UtcNow.AddMinutes(5));

        SetupBooking(booking);

        var result = await Service.ConfirmAsync(booking.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("Pending", result.Error);
        BookingRepository.Verify(r => r.UpdateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task ConfirmAsync_WhenBookingDoesNotExist_ReturnsNotFound()
    {
        BookingRepository
            .Setup(r => r.GetByIdAsync("missing-booking"))
            .ReturnsAsync((Booking?)null);

        var result = await Service.ConfirmAsync("missing-booking");

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Contains("Бронювання", result.Error);
    }

    [Fact]
    public async Task ConfirmAsync_WhenResidentDoesNotExist_ReturnsNotFound()
    {
        var booking = TestData.Booking(paymentDeadline: DateTime.UtcNow.AddMinutes(5));

        SetupBooking(booking);
        ResidentRepository
            .Setup(r => r.GetByIdAsync(booking.ResidentId))
            .ReturnsAsync((Resident?)null);

        var result = await Service.ConfirmAsync(booking.Id);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Contains("Резидента", result.Error);
        WorkspaceRepository.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    private void SetupBooking(Booking booking) =>
        BookingRepository.Setup(r => r.GetByIdAsync(booking.Id)).ReturnsAsync(booking);
}

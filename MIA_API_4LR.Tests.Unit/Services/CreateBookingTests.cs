using Moq;
using MIA_API_4LR.Common;
using MIA_API_4LR.DTOs.Bookings;
using MIA_API_4LR.Models;
using MIA_API_4LR.Tests.Unit.Infrastructure;

namespace MIA_API_4LR.Tests.Unit.Services;

public class CreateBookingTests : BookingServiceTestBase
{
    [Fact]
    public async Task CreateAsync_WithValidData_ReturnsPendingBookingWithPaymentWindow()
    {
        var resident = TestData.Resident();
        var workspace = TestData.Workspace(maxCapacity: 5);
        var dto = new CreateBookingDto
        {
            ResidentId = resident.Id,
            WorkspaceId = workspace.Id,
            StartTime = DateTime.UtcNow.AddHours(3),
            DurationMinutes = 120,
            NumberOfGuests = 2
        };

        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);
        BookingRepository
            .Setup(r => r.HasOverlappingBookingAsync(
                workspace.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync(false);
        BookingRepository
            .Setup(r => r.CreateAsync(It.IsAny<Booking>()))
            .ReturnsAsync((Booking booking) => booking);

        var before = DateTime.UtcNow;

        var result = await Service.CreateAsync(dto);

        Assert.True(result.IsSuccess);

        var booking = result.Value!;
        Assert.Equal(BookingStatus.Pending, booking.Status);
        Assert.Equal(dto.DurationMinutes, booking.DurationMinutes);
        Assert.Equal(dto.NumberOfGuests, booking.NumberOfGuests);
        Assert.Equal(0m, booking.FinalPrice);
        Assert.NotNull(booking.PaymentDeadline);
        Assert.InRange(booking.PaymentDeadline!.Value, before.AddMinutes(15), DateTime.UtcNow.AddMinutes(15));
        Assert.Equal(dto.StartTime, booking.StartTime);

        BookingRepository.Verify(
            r => r.CreateAsync(It.Is<Booking>(b =>
                b.Status == BookingStatus.Pending &&
                b.ResidentId == resident.Id &&
                b.WorkspaceId == workspace.Id &&
                b.PaymentDeadline != null)),
            Times.Once);
        BookingRepository.Verify(
            r => r.HasOverlappingBookingAsync(
                workspace.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null),
            Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenWorkspaceIsInactive_ReturnsConflict()
    {
        var resident = TestData.Resident();
        var workspace = TestData.Workspace(isActive: false);

        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);

        var result = await Service.CreateAsync(ValidDto(resident.Id, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("IsActive", result.Error);
        BookingRepository.Verify(
            r => r.CreateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenStartTimeIsInThePast_ReturnsValidationError()
    {
        var resident = TestData.Resident();
        var workspace = TestData.Workspace();
        var dto = ValidDto(resident.Id, workspace.Id);
        dto.StartTime = DateTime.UtcNow.AddHours(-1);

        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);

        var result = await Service.CreateAsync(dto);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("майбутньому", result.Error);
        BookingRepository.Verify(
            r => r.HasOverlappingBookingAsync(
                It.IsAny<string>(), It.IsAny<DateTime>(), It.IsAny<DateTime>(), It.IsAny<string>()),
            Times.Never);
    }

    [Theory]
    [InlineData(30, 1, "60 хвилин")]
    [InlineData(45, 1, "кратною 30")]
    [InlineData(90, 0, "більшою за 0")]
    [InlineData(90, 11, "перевищує місткість")]
    public async Task CreateAsync_WithInvalidBookingParameters_ReturnsValidationError(
        int durationMinutes, int guests, string expectedMessagePart)
    {
        var resident = TestData.Resident();
        var workspace = TestData.Workspace(maxCapacity: 10);
        var dto = ValidDto(resident.Id, workspace.Id);
        dto.DurationMinutes = durationMinutes;
        dto.NumberOfGuests = guests;

        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);

        var result = await Service.CreateAsync(dto);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains(expectedMessagePart, result.Error);
        BookingRepository.Verify(r => r.CreateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenIntervalOverlaps_ReturnsConflict()
    {
        var resident = TestData.Resident();
        var workspace = TestData.Workspace();

        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync(workspace.Id)).ReturnsAsync(workspace);
        BookingRepository
            .Setup(r => r.HasOverlappingBookingAsync(
                workspace.Id, It.IsAny<DateTime>(), It.IsAny<DateTime>(), null))
            .ReturnsAsync(true);

        var result = await Service.CreateAsync(ValidDto(resident.Id, workspace.Id));

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Conflict, result.ErrorType);
        Assert.Contains("вже зайнятий", result.Error);
        BookingRepository.Verify(r => r.CreateAsync(It.IsAny<Booking>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenResidentDoesNotExist_ReturnsNotFound()
    {
        var dto = ValidDto("missing-resident", "any-workspace");

        ResidentRepository.Setup(r => r.GetByIdAsync("missing-resident")).ReturnsAsync((Resident?)null);

        var result = await Service.CreateAsync(dto);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Contains("Резидента", result.Error);
        WorkspaceRepository.Verify(r => r.GetByIdAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenWorkspaceDoesNotExist_ReturnsNotFound()
    {
        var resident = TestData.Resident();
        var dto = ValidDto(resident.Id, "missing-workspace");

        ResidentRepository.Setup(r => r.GetByIdAsync(resident.Id)).ReturnsAsync(resident);
        WorkspaceRepository.Setup(r => r.GetByIdAsync("missing-workspace")).ReturnsAsync((Workspace?)null);

        var result = await Service.CreateAsync(dto);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.ErrorType);
        Assert.Contains("Робочу зону", result.Error);
        BookingRepository.Verify(r => r.CreateAsync(It.IsAny<Booking>()), Times.Never);
    }

    private static CreateBookingDto ValidDto(string residentId, string workspaceId) =>
        new()
        {
            ResidentId = residentId,
            WorkspaceId = workspaceId,
            StartTime = DateTime.UtcNow.AddDays(1),
            DurationMinutes = 120,
            NumberOfGuests = 2
        };
}

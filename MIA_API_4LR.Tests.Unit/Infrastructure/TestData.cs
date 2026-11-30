using MongoDB.Bson;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Tests.Unit.Infrastructure;

internal static class TestData
{
    public static Resident Resident(
        string? id = null,
        string name = "Тестовий резидент",
        bool isPremium = false) =>
        new()
        {
            Id = id ?? ObjectId.GenerateNewId().ToString(),
            Name = name,
            Phone = "+380501234567",
            IsPremium = isPremium
        };

    public static Workspace Workspace(
        string? id = null,
        WorkspaceType type = WorkspaceType.Desk,
        int maxCapacity = 10,
        decimal hourlyRate = 120m,
        bool isActive = true) =>
        new()
        {
            Id = id ?? ObjectId.GenerateNewId().ToString(),
            Name = "Тестова зона",
            Type = type,
            MaxCapacity = maxCapacity,
            HourlyRate = hourlyRate,
            IsActive = isActive
        };

    public static Booking Booking(
        string? residentId = null,
        string? workspaceId = null,
        DateTime? startTime = null,
        int durationMinutes = 120,
        int numberOfGuests = 2,
        BookingStatus status = BookingStatus.Pending,
        decimal finalPrice = 0m,
        decimal refundAmount = 0m,
        DateTime? paymentDeadline = null) =>
        new()
        {
            Id = ObjectId.GenerateNewId().ToString(),
            ResidentId = residentId ?? ObjectId.GenerateNewId().ToString(),
            WorkspaceId = workspaceId ?? ObjectId.GenerateNewId().ToString(),
            StartTime = startTime ?? DateTime.UtcNow.AddDays(2),
            DurationMinutes = durationMinutes,
            NumberOfGuests = numberOfGuests,
            Status = status,
            FinalPrice = finalPrice,
            RefundAmount = refundAmount,
            CreatedAt = DateTime.UtcNow.AddMinutes(-5),
            PaymentDeadline = paymentDeadline
        };
}

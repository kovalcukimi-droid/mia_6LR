using System.Net;
using System.Net.Http.Json;
using MongoDB.Bson;
using MongoDB.Driver;
using MIA_API_4LR.DTOs.Bookings;
using MIA_API_4LR.Models;
using MIA_API_4LR.Tests.Integration.Infrastructure;

namespace MIA_API_4LR.Tests.Integration.Controllers;

[Collection(IntegrationCollection.Name)]
public class BookingsControllerTests : IntegrationTestBase
{
    public BookingsControllerTests(CoworkingApiFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task GetAll_WithoutToken_Returns401()
    {
        var response = await Client.GetAsync("/api/bookings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetAll_WithToken_Returns200AndEmptyList()
    {
        using var client = await CreateUserClientAsync();

        var bookings = await client.GetFromJsonAsync<List<BookingResponseDto>>(
            "/api/bookings", JsonOptions);

        Assert.NotNull(bookings);
        Assert.Empty(bookings!);
    }

    [Fact]
    public async Task Create_WithValidData_Returns201AndPersistsPendingBooking()
    {
        using var client = await CreateAdminClientAsync();
        var resident = await GetResidentAsync(client);
        var workspace = await GetWorkspaceAsync(client, WorkspaceType.Desk, minCapacity: 2);
        var start = DateTime.UtcNow.AddDays(2);

        var response = await client.PostAsJsonAsync(
            "/api/bookings",
            NewBooking(resident.Id, workspace.Id, start, durationMinutes: 120, guests: 2),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var created = await ReadBookingAsync(response);
        Assert.Equal(BookingStatus.Pending, created.Status);
        Assert.Equal(start, created.StartTime);
        Assert.Equal(start.AddMinutes(120), created.EndTime);
        Assert.Equal(0m, created.FinalPrice);
        Assert.NotNull(created.PaymentDeadline);
        Assert.Contains($"/api/bookings/{created.Id}", response.Headers.Location!.ToString());

        var stored = await Factory
            .GetCollection<Booking>("bookings")
            .Find(b => b.Id == created.Id)
            .FirstOrDefaultAsync();

        Assert.NotNull(stored);
        Assert.Equal(BookingStatus.Pending, stored!.Status);
        Assert.Equal(resident.Id, stored.ResidentId);
        Assert.Equal(workspace.Id, stored.WorkspaceId);
        Assert.NotNull(stored.PaymentDeadline);
    }

    [Fact]
    public async Task Create_WithDurationBelowMinimum_Returns400FromModelValidation()
    {
        using var client = await CreateAdminClientAsync();
        var resident = await GetResidentAsync(client);
        var workspace = await GetWorkspaceAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/bookings",
            NewBooking(resident.Id, workspace.Id, DateTime.UtcNow.AddDays(1), durationMinutes: 30),
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("60 до 1440", body);
    }

    [Fact]
    public async Task Create_WithDurationNotMultipleOfThirty_Returns400FromService()
    {
        using var client = await CreateAdminClientAsync();
        var resident = await GetResidentAsync(client);
        var workspace = await GetWorkspaceAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/bookings",
            NewBooking(resident.Id, workspace.Id, DateTime.UtcNow.AddDays(1), durationMinutes: 75),
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains("кратною 30", body);
    }

    [Fact]
    public async Task Create_WithUnknownResident_Returns404()
    {
        using var client = await CreateAdminClientAsync();
        var workspace = await GetWorkspaceAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/bookings",
            NewBooking(ObjectId.GenerateNewId().ToString(), workspace.Id, DateTime.UtcNow.AddDays(1)),
            JsonOptions);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_WithOverlappingInterval_Returns409()
    {
        using var client = await CreateAdminClientAsync();
        var resident = await GetResidentAsync(client);
        var workspace = await GetWorkspaceAsync(client);
        var start = DateTime.UtcNow.AddDays(3);

        var first = await client.PostAsJsonAsync(
            "/api/bookings",
            NewBooking(resident.Id, workspace.Id, start, durationMinutes: 120),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);

        var second = await client.PostAsJsonAsync(
            "/api/bookings",
            NewBooking(resident.Id, workspace.Id, start.AddMinutes(60), durationMinutes: 60),
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);

        var body = await second.Content.ReadAsStringAsync();
        Assert.Contains("зайнятий", body);
    }

    [Fact]
    public async Task GetById_WithExistingBooking_Returns200()
    {
        using var client = await CreateAdminClientAsync();
        var booking = await CreateBookingAsync(client);

        var response = await client.GetAsync($"/api/bookings/{booking.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var fetched = await ReadBookingAsync(response);
        Assert.Equal(booking.Id, fetched.Id);
    }

    [Fact]
    public async Task GetById_WithUnknownId_Returns404()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync($"/api/bookings/{ObjectId.GenerateNewId()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Confirm_WithPendingBooking_Returns200AndUpdatesDatabase()
    {
        using var client = await CreateAdminClientAsync();
        var booking = await CreateBookingAsync(client, durationMinutes: 240);

        var response = await client.PutAsync($"/api/bookings/{booking.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var confirmation = await response.Content.ReadFromJsonAsync<BookingConfirmationDto>(JsonOptions);
        Assert.NotNull(confirmation);
        Assert.Equal(BookingStatus.Confirmed, confirmation!.Status);
        Assert.True(confirmation.FinalPrice > 0);
        Assert.Equal(confirmation.RentalPrice - confirmation.DiscountAmount + confirmation.CleaningFee, confirmation.FinalPrice);

        var stored = await Factory
            .GetCollection<Booking>("bookings")
            .Find(b => b.Id == booking.Id)
            .FirstOrDefaultAsync();

        Assert.NotNull(stored);
        Assert.Equal(BookingStatus.Confirmed, stored!.Status);
        Assert.Equal(confirmation.FinalPrice, stored.FinalPrice);
        Assert.NotNull(stored.ConfirmedAt);
    }

    [Fact]
    public async Task Confirm_WhenBookingAlreadyConfirmed_Returns409()
    {
        using var client = await CreateAdminClientAsync();
        var booking = await CreateBookingAsync(client);

        var first = await client.PutAsync($"/api/bookings/{booking.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);

        var second = await client.PutAsync($"/api/bookings/{booking.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.Conflict, second.StatusCode);
    }

    [Fact]
    public async Task Cancel_WithConfirmedBookingMoreThanDayAhead_Returns200AndFullRefund()
    {
        using var client = await CreateAdminClientAsync();
        var booking = await CreateBookingAsync(client, startTime: DateTime.UtcNow.AddDays(3));

        var confirm = await client.PutAsync($"/api/bookings/{booking.Id}/confirm", null);
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);

        var response = await client.PutAsync($"/api/bookings/{booking.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var cancellation = await response.Content.ReadFromJsonAsync<BookingCancellationDto>(JsonOptions);
        Assert.NotNull(cancellation);
        Assert.Equal(BookingStatus.Cancelled, cancellation!.Status);
        Assert.Equal(0m, cancellation.Penalty);
        Assert.Equal(cancellation.PaidAmount, cancellation.RefundAmount);

        var stored = await Factory
            .GetCollection<Booking>("bookings")
            .Find(b => b.Id == booking.Id)
            .FirstOrDefaultAsync();

        Assert.NotNull(stored);
        Assert.Equal(BookingStatus.Cancelled, stored!.Status);
        Assert.Equal(cancellation.RefundAmount, stored.RefundAmount);
    }

    [Fact]
    public async Task Cancel_WhenBookingIsPending_Returns409()
    {
        using var client = await CreateAdminClientAsync();
        var booking = await CreateBookingAsync(client);

        var response = await client.PutAsync($"/api/bookings/{booking.Id}/cancel", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Delete_AsAdmin_Returns204AndRemovesDocument()
    {
        using var client = await CreateAdminClientAsync();
        var booking = await CreateBookingAsync(client);

        var response = await client.DeleteAsync($"/api/bookings/{booking.Id}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        var stored = await Factory
            .GetCollection<Booking>("bookings")
            .Find(b => b.Id == booking.Id)
            .FirstOrDefaultAsync();

        Assert.Null(stored);
    }

    [Fact]
    public async Task Delete_AsRegularUser_Returns403()
    {
        using var admin = await CreateAdminClientAsync();
        using var user = await CreateUserClientAsync();

        var booking = await CreateBookingAsync(admin);

        var response = await user.DeleteAsync($"/api/bookings/{booking.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetStatistics_AsAdmin_ReturnsAggregatedData()
    {
        using var client = await CreateAdminClientAsync();
        var booking = await CreateBookingAsync(client);
        await client.PutAsync($"/api/bookings/{booking.Id}/confirm", null);

        var statistics = await client.GetFromJsonAsync<BookingStatisticsDto>(
            "/api/bookings/statistics", JsonOptions);

        Assert.NotNull(statistics);
        Assert.Equal(1, statistics!.TotalBookings);
        Assert.Equal(1, statistics.ConfirmedCount);
        Assert.Equal(0, statistics.PendingCount);
        Assert.True(statistics.ConfirmedRevenue > 0);
        Assert.Equal(1, statistics.TopWorkspaceBookings);
    }

    [Fact]
    public async Task GetStatistics_AsRegularUser_Returns403()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync("/api/bookings/statistics");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetResidentSummary_ReturnsAggregatedDataForResident()
    {
        using var client = await CreateAdminClientAsync();
        var booking = await CreateBookingAsync(client);

        var summary = await client.GetFromJsonAsync<ResidentBookingSummaryDto>(
            $"/api/bookings/residents/{booking.ResidentId}/summary", JsonOptions);

        Assert.NotNull(summary);
        Assert.Equal(booking.ResidentId, summary!.ResidentId);
        Assert.Equal(1, summary.TotalBookings);
        Assert.Equal(booking.WorkspaceId, summary.FavoriteWorkspaceId);
        Assert.NotNull(summary.LastBookingStart);
    }

    [Fact]
    public async Task GetResidentSummary_WithUnknownResident_Returns404()
    {
        using var client = await CreateAdminClientAsync();

        var response = await client.GetAsync(
            $"/api/bookings/residents/{ObjectId.GenerateNewId()}/summary");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private async Task<BookingResponseDto> CreateBookingAsync(
        HttpClient client,
        DateTime? startTime = null,
        int durationMinutes = 120)
    {
        var resident = await GetResidentAsync(client);
        var workspace = await GetWorkspaceAsync(client);

        var response = await client.PostAsJsonAsync(
            "/api/bookings",
            NewBooking(
                resident.Id,
                workspace.Id,
                startTime ?? DateTime.UtcNow.AddDays(2),
                durationMinutes),
            JsonOptions);

        response.EnsureSuccessStatusCode();

        return await ReadBookingAsync(response);
    }
}

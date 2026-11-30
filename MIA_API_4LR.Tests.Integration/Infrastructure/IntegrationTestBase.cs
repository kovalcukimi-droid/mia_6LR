using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MIA_API_4LR.DTOs.Auth;
using MIA_API_4LR.DTOs.Bookings;
using MIA_API_4LR.DTOs.Residents;
using MIA_API_4LR.DTOs.Workspaces;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Tests.Integration.Infrastructure;

public abstract class IntegrationTestBase : IAsyncLifetime
{
    protected static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    protected IntegrationTestBase(CoworkingApiFactory factory)
    {
        Factory = factory;
    }

    protected CoworkingApiFactory Factory { get; }

    protected HttpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await Factory.ResetDatabaseAsync();
        Client = Factory.CreateClient();
    }

    public Task DisposeAsync()
    {
        Client.Dispose();
        return Task.CompletedTask;
    }

    protected Task<HttpClient> CreateAdminClientAsync() =>
        CreateAuthorizedClientAsync("admin@coworking.local", "Admin123!");

    protected Task<HttpClient> CreateUserClientAsync() =>
        CreateAuthorizedClientAsync("user@coworking.local", "User123!");

    protected async Task<ResidentResponseDto> GetResidentAsync(HttpClient client, bool premium = false)
    {
        var residents = await client.GetFromJsonAsync<List<ResidentResponseDto>>(
            "/api/residents", JsonOptions);

        return residents!.First(r => r.IsPremium == premium);
    }

    protected async Task<WorkspaceResponseDto> GetWorkspaceAsync(
        HttpClient client,
        WorkspaceType type = WorkspaceType.Desk,
        int minCapacity = 1)
    {
        var workspaces = await client.GetFromJsonAsync<List<WorkspaceResponseDto>>(
            "/api/workspaces", JsonOptions);

        return workspaces!.First(w => w.Type == type && w.IsActive && w.MaxCapacity >= minCapacity);
    }

    protected static CreateBookingDto NewBooking(
        string residentId,
        string workspaceId,
        DateTime startTime,
        int durationMinutes = 120,
        int guests = 1) =>
        new()
        {
            ResidentId = residentId,
            WorkspaceId = workspaceId,
            StartTime = startTime,
            DurationMinutes = durationMinutes,
            NumberOfGuests = guests
        };

    protected static async Task<BookingResponseDto> ReadBookingAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<BookingResponseDto>(JsonOptions))!;

    private async Task<HttpClient> CreateAuthorizedClientAsync(string email, string password)
    {
        var client = Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto { Email = email, Password = password },
            JsonOptions);

        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", auth!.AccessToken);

        return client;
    }
}

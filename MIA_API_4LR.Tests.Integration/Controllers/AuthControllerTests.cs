using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using MongoDB.Driver;
using MIA_API_4LR.DTOs.Auth;
using MIA_API_4LR.Models;
using MIA_API_4LR.Tests.Integration.Infrastructure;

namespace MIA_API_4LR.Tests.Integration.Controllers;

[Collection(IntegrationCollection.Name)]
public class AuthControllerTests : IntegrationTestBase
{
    public AuthControllerTests(CoworkingApiFactory factory)
        : base(factory)
    {
    }

    [Fact]
    public async Task Login_WithSeededAdmin_ReturnsAccessAndRefreshTokens()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto { Email = "admin@coworking.local", Password = "Admin123!" },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
        Assert.NotNull(auth);
        Assert.False(string.IsNullOrWhiteSpace(auth!.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(auth.RefreshToken));
        Assert.Equal("Admin", auth.Role);
        Assert.True(auth.AccessTokenExpiresAt > DateTime.UtcNow);
        Assert.True(auth.RefreshTokenExpiresAt > auth.AccessTokenExpiresAt);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto { Email = "admin@coworking.local", Password = "wrong-password" },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithInvalidEmailFormat_Returns400()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto { Email = "not-an-email", Password = "whatever" },
            JsonOptions);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Register_WithNewEmail_CreatesUserWithHashedPassword()
    {
        const string email = "new.resident@coworking.local";
        const string password = "Secret123!";

        var response = await Client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterDto { Email = email, Password = password },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var auth = await response.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
        Assert.Equal("User", auth!.Role);

        var user = await Factory
            .GetCollection<User>("users")
            .Find(u => u.Email == email)
            .FirstOrDefaultAsync();

        Assert.NotNull(user);
        Assert.NotEqual(password, user!.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify(password, user.PasswordHash));

        var login = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto { Email = email, Password = password },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
    }

    [Fact]
    public async Task Register_WithExistingEmail_Returns409()
    {
        var response = await Client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterDto { Email = "user@coworking.local", Password = "Secret123!" },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Refresh_WithValidToken_ReturnsRotatedPairAndInvalidatesOldToken()
    {
        var login = await Client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginDto { Email = "user@coworking.local", Password = "User123!" },
            JsonOptions);

        var initial = await login.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);

        var refresh = await Client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequestDto { RefreshToken = initial!.RefreshToken },
            JsonOptions);

        Assert.Equal(HttpStatusCode.OK, refresh.StatusCode);

        var rotated = await refresh.Content.ReadFromJsonAsync<AuthResponseDto>(JsonOptions);
        Assert.NotNull(rotated);
        Assert.NotEqual(initial.RefreshToken, rotated!.RefreshToken);

        var reuse = await Client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshTokenRequestDto { RefreshToken = initial.RefreshToken },
            JsonOptions);

        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithInvalidToken_Returns401()
    {
        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", "invalid.jwt.token");

        var response = await Client.GetAsync("/api/bookings");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedEndpoint_WithValidUserToken_Returns200()
    {
        using var client = await CreateUserClientAsync();

        var response = await client.GetAsync("/api/bookings");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }
}

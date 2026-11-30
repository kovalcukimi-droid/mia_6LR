using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using MIA_API_4LR.Models;

namespace MIA_API_4LR.Data;

public class MongoDbInitializer
{
    private readonly MongoDbContext _context;
    private readonly ILogger<MongoDbInitializer> _logger;

    public MongoDbInitializer(MongoDbContext context, ILogger<MongoDbInitializer> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task InitializeAsync()
    {
        await EnsureIndexesAsync();
        await SeedUsersAsync();
        await SeedDomainDataAsync();
    }

    private async Task EnsureIndexesAsync()
    {
        try
        {
            var emailIndex = new CreateIndexModel<User>(
                Builders<User>.IndexKeys.Ascending(u => u.Email),
                new CreateIndexOptions { Unique = true, Name = "ux_users_email" });

            await _context.Users.Indexes.CreateOneAsync(emailIndex);

            var refreshTokenIndex = new CreateIndexModel<User>(
                Builders<User>.IndexKeys.Ascending(u => u.RefreshToken),
                new CreateIndexOptions { Name = "ix_users_refreshToken" });

            await _context.Users.Indexes.CreateOneAsync(refreshTokenIndex);

            var bookingIndex = new CreateIndexModel<Booking>(
                Builders<Booking>.IndexKeys.Ascending(b => b.WorkspaceId).Ascending(b => b.StartTime),
                new CreateIndexOptions { Name = "ix_bookings_workspace_start" });

            await _context.Bookings.Indexes.CreateOneAsync(bookingIndex);
        }
        catch (MongoCommandException ex) when (ex.Message.Contains("available disk space", StringComparison.OrdinalIgnoreCase))
        {
            // На Railway Trial диск MongoDB може мати < 500 МБ вільного місця, через що createIndexes заборонено сервером.
            _logger.LogWarning(ex, "Пропущено створення індексів MongoDB через обмеження вільного місця на диску.");
        }
    }

    private async Task SeedUsersAsync()
    {
        if (await _context.Users.CountDocumentsAsync(FilterDefinition<User>.Empty) > 0)
        {
            return;
        }

        var users = new List<User>
        {
            new()
            {
                Email = "admin@coworking.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                Role = UserRole.Admin
            },
            new()
            {
                Email = "user@coworking.local",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("User123!"),
                Role = UserRole.User
            }
        };

        await _context.Users.InsertManyAsync(users);
    }

    private async Task SeedDomainDataAsync()
    {
        if (await _context.Residents.CountDocumentsAsync(FilterDefinition<Resident>.Empty) == 0)
        {
            await _context.Residents.InsertManyAsync(new List<Resident>
            {
                new() { Name = "Арсен Коваль", Phone = "+380971234567", IsPremium = true },
                new() { Name = "Олена Петренко", Phone = "+380501112233", IsPremium = false },
                new() { Name = "Ігор Мельник", Phone = "+380631234567", IsPremium = false }
            });
        }

        if (await _context.Workspaces.CountDocumentsAsync(FilterDefinition<Workspace>.Empty) == 0)
        {
            await _context.Workspaces.InsertManyAsync(new List<Workspace>
            {
                new() { Name = "Робочий стіл A-1", Type = WorkspaceType.Desk, MaxCapacity = 1, HourlyRate = 120m, IsActive = true },
                new() { Name = "Open Space B", Type = WorkspaceType.Desk, MaxCapacity = 12, HourlyRate = 90m, IsActive = true },
                new() { Name = "Переговорна кімната Alpha", Type = WorkspaceType.MeetingRoom, MaxCapacity = 10, HourlyRate = 500m, IsActive = true },
                new() { Name = "Переговорна кімната Beta", Type = WorkspaceType.MeetingRoom, MaxCapacity = 6, HourlyRate = 450m, IsActive = true }
            });
        }
    }
}

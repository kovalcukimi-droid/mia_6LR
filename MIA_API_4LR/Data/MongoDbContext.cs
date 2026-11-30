using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MIA_API_4LR.Models;
using MIA_API_4LR.Settings;

namespace MIA_API_4LR.Data;

public class MongoDbContext
{
    public IMongoDatabase Database { get; }

    public MongoDbContext(IMongoClient client, IOptions<MongoDbSettings> settings)
    {
        Database = client.GetDatabase(settings.Value.DatabaseName);
    }

    public IMongoCollection<Resident> Residents => Database.GetCollection<Resident>("residents");

    public IMongoCollection<Workspace> Workspaces => Database.GetCollection<Workspace>("workspaces");

    public IMongoCollection<Booking> Bookings => Database.GetCollection<Booking>("bookings");

    public IMongoCollection<User> Users => Database.GetCollection<User>("users");
}

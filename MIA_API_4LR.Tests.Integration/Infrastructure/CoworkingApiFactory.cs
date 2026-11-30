using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using MIA_API_4LR.Data;
using MIA_API_4LR.Settings;
using Mongo2Go;
using MongoDB.Driver;

namespace MIA_API_4LR.Tests.Integration.Infrastructure;

public sealed class CoworkingApiFactory : WebApplicationFactory<Program>
{
    public const string TestDatabaseName = "coworking_lw5_integration";

    private readonly MongoDbRunner _mongoRunner;

    public CoworkingApiFactory()
    {
        _mongoRunner = MongoDbRunner.Start(additionalMongodArguments: "--quiet");
    }

    public string ConnectionString => _mongoRunner.ConnectionString;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IMongoClient>();
            services.AddSingleton<IMongoClient>(_ => new MongoClient(ConnectionString));

            services.RemoveAll<IOptions<MongoDbSettings>>();
            services.AddSingleton(Options.Create(new MongoDbSettings
            {
                ConnectionString = ConnectionString,
                DatabaseName = TestDatabaseName
            }));
        });
    }

    public async Task ResetDatabaseAsync()
    {
        var client = Services.GetRequiredService<IMongoClient>();
        await client.DropDatabaseAsync(TestDatabaseName);

        var initializer = Services.GetRequiredService<MongoDbInitializer>();
        await initializer.InitializeAsync();
    }

    public IMongoCollection<T> GetCollection<T>(string name) =>
        Services.GetRequiredService<IMongoClient>()
            .GetDatabase(TestDatabaseName)
            .GetCollection<T>(name);

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _mongoRunner.Dispose();
        }
    }
}

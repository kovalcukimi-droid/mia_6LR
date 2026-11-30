namespace MIA_API_4LR.Tests.Integration.Infrastructure;

[CollectionDefinition(Name)]
public sealed class IntegrationCollection : ICollectionFixture<CoworkingApiFactory>
{
    public const string Name = "Integration API";
}

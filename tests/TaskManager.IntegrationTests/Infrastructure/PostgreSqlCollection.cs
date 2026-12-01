namespace TaskManager.IntegrationTests.Infrastructure;

[CollectionDefinition(Name)]
public sealed class PostgreSqlCollection : ICollectionFixture<TaskApiFactory>
{
    public const string Name = "PostgreSQL";
}

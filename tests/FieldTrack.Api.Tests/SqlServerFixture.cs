using Testcontainers.MsSql;

namespace FieldTrack.Api.Tests;

// Starts one real SQL Server in Docker for the whole test run (Testcontainers),
// then removes it when the tests finish. Docker has to be running.
public class SqlServerFixture : IAsyncLifetime
{
    public MsSqlContainer Container { get; } = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2025-latest").Build();

    public Task InitializeAsync() => Container.StartAsync();

    public Task DisposeAsync() => Container.DisposeAsync().AsTask();
}

// Every API test class in this collection shares the one SQL Server above.
[CollectionDefinition("Api")]
public class ApiCollection : ICollectionFixture<SqlServerFixture>;

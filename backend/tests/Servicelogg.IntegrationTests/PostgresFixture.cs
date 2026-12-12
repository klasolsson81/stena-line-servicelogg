using Npgsql;
using Testcontainers.PostgreSql;

namespace Servicelogg.IntegrationTests;

// One PostgreSQL container for the whole test run. Every test creates its own empty database in it, so that no
// test sees another test's data.
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder("postgres:17").Build();

    public async ValueTask InitializeAsync() => await container.StartAsync();

    public ValueTask DisposeAsync() => container.DisposeAsync();

    public async Task<string> CreateDatabaseAsync()
    {
        var name = $"test_{Guid.NewGuid():N}";
        await using var dataSource = NpgsqlDataSource.Create(container.GetConnectionString());
        await using var command = dataSource.CreateCommand($"CREATE DATABASE {name}");
        await command.ExecuteNonQueryAsync();

        // A pool would keep an idle connection open to every test database, and PostgreSQL allows about 100 in all.
        return new NpgsqlConnectionStringBuilder(container.GetConnectionString()) { Database = name, Pooling = false }
            .ConnectionString;
    }

    // Zero tables means that the API stopped before it migrated the database.
    public static async Task<long> CountTablesAsync(string database)
    {
        await using var dataSource = NpgsqlDataSource.Create(database);
        await using var command = dataSource.CreateCommand(
            "SELECT count(*) FROM information_schema.tables WHERE table_schema = 'public'");
        return (long)(await command.ExecuteScalarAsync(TestContext.Current.CancellationToken))!;
    }
}

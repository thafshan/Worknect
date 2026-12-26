
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Worknect.Api.Data;

namespace Worknect.Api.Tests;

public sealed class PostgreSqlIntegrationFixture : IAsyncLifetime
{
    private const string DatabaseName = "worknect_test_db";
    private const string DatabaseUser = "worknect_app";

    private readonly string _schemaName =
        $"worknect_it_{Guid.NewGuid():N}";

    private string? _connectionString;

    public string SchemaName => _schemaName;

    public async Task InitializeAsync()
    {
        string password =
            Environment.GetEnvironmentVariable("WORKNECT_TEST_DB_PASSWORD")
            ?? throw new InvalidOperationException(
                "WORKNECT_TEST_DB_PASSWORD is not configured. " +
                "Set it in PowerShell before running integration tests."
            );

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = "localhost",
            Port = 5432,
            Database = DatabaseName,
            Username = DatabaseUser,
            Password = password,
            Pooling = false,
            Timeout = 15,
            CommandTimeout = 30
        };

        string baseConnectionString = builder.ConnectionString;

        // Create an isolated schema for this fixture.
        await using (var connection =
            new NpgsqlConnection(baseConnectionString))
        {
            await connection.OpenAsync();

            await using var command = connection.CreateCommand();

            command.CommandText =
                $"CREATE SCHEMA \"{_schemaName}\"";

            await command.ExecuteNonQueryAsync();
        }

        try
        {
            // Restrict EF Core operations to the isolated schema.
            builder.SearchPath = _schemaName;
            _connectionString = builder.ConnectionString;

            await using var dbContext = CreateDbContext();

            // Apply the actual PostgreSQL migrations.
            await dbContext.Database.MigrateAsync();
        }
        catch
        {
            await DropSchemaAsync(baseConnectionString);
            throw;
        }
    }

    public WorknectDbContext CreateDbContext()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException(
                "The PostgreSQL integration fixture has not been initialized."
            );
        }

        var options =
            new DbContextOptionsBuilder<WorknectDbContext>()
                .UseNpgsql(
                    _connectionString,
                    npgsqlOptions =>
                        npgsqlOptions.MigrationsAssembly(
                            typeof(WorknectDbContext).Assembly.FullName
                        )
                )
                .Options;

        return new WorknectDbContext(options);
    }

    public async Task ResetDatabaseAsync()
    {
        if (string.IsNullOrWhiteSpace(_connectionString))
        {
            throw new InvalidOperationException(
                "The PostgreSQL integration fixture has not been initialized."
            );
        }

        await using var connection =
            new NpgsqlConnection(_connectionString);

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        // Delete identity records and dependent records.
        command.CommandText =
            $"TRUNCATE TABLE \"{_schemaName}\".users CASCADE";

        await command.ExecuteNonQueryAsync();
    }

    public async Task DisposeAsync()
    {
        string password =
            Environment.GetEnvironmentVariable("WORKNECT_TEST_DB_PASSWORD")
            ?? throw new InvalidOperationException(
                "WORKNECT_TEST_DB_PASSWORD is missing during cleanup."
            );

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = "localhost",
            Port = 5432,
            Database = DatabaseName,
            Username = DatabaseUser,
            Password = password,
            Pooling = false,
            Timeout = 15
        };

        await DropSchemaAsync(builder.ConnectionString);
    }

    private async Task DropSchemaAsync(string connectionString)
    {
        await using var connection =
            new NpgsqlConnection(connectionString);

        await connection.OpenAsync();

        await using var command = connection.CreateCommand();

        command.CommandText =
            $"DROP SCHEMA IF EXISTS \"{_schemaName}\" CASCADE";

        await command.ExecuteNonQueryAsync();
    }
}

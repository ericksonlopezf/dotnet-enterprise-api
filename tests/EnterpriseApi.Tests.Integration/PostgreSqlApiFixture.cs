// Copyright © Erickson Lopez. MIT License.
using System.Threading.Tasks;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;
using Xunit;

namespace EnterpriseApi.Tests.Integration;

public sealed class PostgreSqlApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("enterprise_api_test")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    public string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        await using var conn = new NpgsqlConnection(ConnectionString);
        await conn.OpenAsync();

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = """
            CREATE TABLE IF NOT EXISTS products (
                id UUID PRIMARY KEY,
                name VARCHAR(200) NOT NULL,
                description TEXT NOT NULL,
                price NUMERIC(18,2) NOT NULL,
                stock_quantity INT NOT NULL,
                is_active BOOLEAN NOT NULL DEFAULT TRUE,
                created_at TIMESTAMPTZ NOT NULL,
                updated_at TIMESTAMPTZ NULL,
                deleted_at TIMESTAMPTZ NULL
            );

            CREATE INDEX IF NOT EXISTS ix_products_active_created
            ON products (is_active, created_at DESC) WHERE deleted_at IS NULL;
            """;
        await cmd.ExecuteNonQueryAsync();

        Factory = new WebApplicationFactory<Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Testing");
                builder.UseSetting("ConnectionStrings:DefaultConnection", ConnectionString);
                builder.UseSetting("Jwt:SecretKey", "IntegrationTestSuperSecretKeyAtLeast32CharactersLong!");
                builder.UseSetting("Jwt:Issuer", "EnterpriseApi");
                builder.UseSetting("Jwt:Audience", "EnterpriseApi.Client");
                builder.UseSetting("Jwt:ExpiresMinutes", "60");
            });
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        await _postgres.DisposeAsync();
    }
}

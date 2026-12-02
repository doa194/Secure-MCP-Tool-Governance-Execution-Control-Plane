// Shared PostgreSQL 19 fixture. The container is initialized by the SAME role bootstrap script the
// deployment uses (deploy/config/postgres/init/00-roles.sh), then both owners' migrations run exactly as in
// production: as the migrator login acting through its NOLOGIN owner role. Tests then connect as the
// least-privileged runtime roles, so grant mistakes surface here rather than in the running system.
using System.Security.Cryptography;
using System.Text;
using DotNet.Testcontainers.Builders;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SecureMcp.Broker.Persistence;
using SecureMcp.Governance.Persistence;
using Testcontainers.PostgreSql;

namespace SecureMcp.IntegrationTests;

public sealed class PostgresFixture : IAsyncLifetime
{
    public const string Image = "postgres:19.0@sha256:4ea94de574c17f0372722806c949757050fbb1cd7648410fe45d6bba275cc00e";

    private static readonly string[] SecretNames =
    [
        "governance_db_password", "governance_migrator_password", "broker_db_password", "broker_migrator_password",
        "keycloak_db_password", "evidence_reader_password",
    ];

    private readonly Dictionary<string, string> _passwords = SecretNames.ToDictionary(n => n, _ => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)));
    private PostgreSqlContainer _container = null!;

    public async ValueTask InitializeAsync()
    {
        var builder = new PostgreSqlBuilder(Image).WithUsername("postgres").WithPassword(Convert.ToHexString(RandomNumberGenerator.GetBytes(16))).WithDatabase("postgres")
            .WithResourceMapping(File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "00-roles.sh")), FilePath.Of("/docker-entrypoint-initdb.d/00-roles.sh"));
        foreach (var (name, value) in _passwords)
        {
            builder = builder.WithResourceMapping(Encoding.UTF8.GetBytes(value), FilePath.Of($"/run/secrets/{name}"));
        }
        _container = builder.Build();
        await _container.StartAsync();

        await using (var governance = new GovernanceDbContext(GovernanceOptions(Migrator("governance"))))
        {
            await governance.Database.MigrateAsync();
        }
        await using (var broker = new BrokerDbContext(BrokerOptions(Migrator("broker"))))
        {
            await broker.Database.MigrateAsync();
        }
    }

    public string Connection(string user, string? role = null)
    {
        var csb = new NpgsqlConnectionStringBuilder(_container.GetConnectionString())
        {
            Database = "mcp_governance",
            Username = user,
            Password = user == "postgres" ? new NpgsqlConnectionStringBuilder(_container.GetConnectionString()).Password : _passwords[PasswordName(user)],
            Pooling = false,
        };
        if (role is not null)
        {
            csb.Options = $"-c role={role}";
        }
        return csb.ConnectionString;
    }

    private string Migrator(string owner) => Connection($"{owner}_migrator", $"{owner}_owner");

    private static string PasswordName(string user) => user switch
    {
        "governance_runtime" => "governance_db_password",
        "broker_runtime" => "broker_db_password",
        _ => user + "_password",
    };

    public static DbContextOptions<GovernanceDbContext> GovernanceOptions(string connection) => new DbContextOptionsBuilder<GovernanceDbContext>()
        .UseNpgsql(connection, o => o.MigrationsHistoryTable("__ef_migrations_history", "governance")).Options;

    public static DbContextOptions<BrokerDbContext> BrokerOptions(string connection) => new DbContextOptionsBuilder<BrokerDbContext>()
        .UseNpgsql(connection, o => o.MigrationsHistoryTable("__ef_migrations_history", "execution")).Options;

    public GovernanceDbContext GovernanceRuntime() => new(GovernanceOptions(Connection("governance_runtime")));

    public BrokerDbContext BrokerRuntime() => new(BrokerOptions(Connection("broker_runtime")));

    // Superuser access is used ONLY to arrange fixtures and to simulate an attacker with database access.
    public async Task ExecuteAsSuperuserAsync(string sql)
    {
        await using var connection = new NpgsqlConnection(Connection("postgres"));
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync() => await _container.DisposeAsync();
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "postgres";
}

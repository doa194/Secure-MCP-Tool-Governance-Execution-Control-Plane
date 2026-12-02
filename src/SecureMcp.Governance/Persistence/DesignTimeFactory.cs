// Design-time factory used only by "dotnet ef migrations add". It never connects to a database and is
// not used at runtime (runtime connection strings are built from secret files in Program.cs).
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace SecureMcp.Governance.Persistence;

internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<GovernanceDbContext>
{
    public GovernanceDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<GovernanceDbContext>()
        .UseNpgsql("Host=design-time-only;Database=mcp_governance", o => o.MigrationsHistoryTable("__ef_migrations_history", "governance"))
        .Options);
}

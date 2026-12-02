// Broker-owned persistence (schemas "execution" and "credential_lifecycle"). It records execution
// preparation, admission association, work ownership (worker + generation + lease), individual dispatch
// attempts, evidence-based effect/result outcomes and credential cleanup obligations. It never contains
// raw downstream secrets, and it never maps Governance tables (cross-owner access uses HTTP contracts).
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SecureMcp.Broker.Persistence;

public sealed class ExecutionRecord
{
    public Guid ExecutionId { get; set; }
    public Guid AuthorityId { get; set; }
    public Guid InvocationId { get; set; }
    public string IntentDigest { get; set; } = "";
    public string ServerId { get; set; } = "";
    public string UpstreamTool { get; set; } = "";
    public string RetrySafety { get; set; } = "non_idempotent";
    public string Lifecycle { get; set; } = "preparing";
    public string Effect { get; set; } = "not_dispatched";
    public string ResultDisposition { get; set; } = "none";
    public JsonObject? Result { get; set; }
    public string? ReasonCode { get; set; }
    public string CleanupStatus { get; set; } = "not_required";
    public string? WorkerId { get; set; }
    public long WorkGeneration { get; set; }
    public DateTimeOffset? LeaseExpiresAt { get; set; }
    public bool CancellationRequested { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset UpdatedAt { get; set; }
    public int Version { get; set; }
}

public sealed class AttemptRecord
{
    public Guid AttemptId { get; set; }
    public Guid ExecutionId { get; set; }
    public int AttemptNumber { get; set; }
    public long WorkGeneration { get; set; }
    public string State { get; set; } = "prepared";
    public DateTimeOffset PreparedAt { get; set; }
    public DateTimeOffset? CommittedAt { get; set; }
    public DateTimeOffset? RespondedAt { get; set; }
    public string? Outcome { get; set; }
    public string? ErrorCategory { get; set; }
}

public sealed class ExecutionTransition
{
    public Guid TransitionId { get; set; }
    public Guid ExecutionId { get; set; }
    public string FromState { get; set; } = "";
    public string ToState { get; set; } = "";
    public string? Reason { get; set; }
    public DateTimeOffset At { get; set; }
}

public sealed class CredentialLease
{
    public Guid CleanupId { get; set; }
    public Guid ExecutionId { get; set; }
    public string ProfileId { get; set; } = "";
    // Restricted operational metadata: the Vault lease id, never the credential itself.
    public string LeaseId { get; set; } = "";
    public DateTimeOffset IssuedAt { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public string CleanupStatus { get; set; } = "pending";
    public int CleanupAttempts { get; set; }
    public DateTimeOffset? LastAttemptAt { get; set; }
}

public sealed class BrokerAuditEvent
{
    public string StreamId { get; set; } = "";
    public long Sequence { get; set; }
    public Guid EventId { get; set; }
    public string EventType { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
    public JsonObject Body { get; set; } = new();
    public string PreviousHash { get; set; } = "";
    public string EventHash { get; set; } = "";
}

public sealed class BrokerAuditHead
{
    public string StreamId { get; set; } = "";
    public long Sequence { get; set; }
    public string HeadHash { get; set; } = "";
}

public sealed class BrokerDbContext(DbContextOptions<BrokerDbContext> options) : DbContext(options)
{
    public DbSet<ExecutionRecord> Executions => Set<ExecutionRecord>();
    public DbSet<AttemptRecord> Attempts => Set<AttemptRecord>();
    public DbSet<ExecutionTransition> Transitions => Set<ExecutionTransition>();
    public DbSet<CredentialLease> Leases => Set<CredentialLease>();
    public DbSet<BrokerAuditEvent> AuditEvents => Set<BrokerAuditEvent>();
    public DbSet<BrokerAuditHead> AuditHeads => Set<BrokerAuditHead>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<ExecutionRecord>(e =>
        {
            e.ToTable("executions", "execution");
            e.HasKey(x => x.ExecutionId);
            // One execution per authority and per invocation: a duplicate submission resolves the existing one.
            e.HasIndex(x => x.AuthorityId).IsUnique();
            e.HasIndex(x => x.InvocationId).IsUnique();
            e.HasIndex(x => new { x.Lifecycle, x.LeaseExpiresAt });
            Json(e.Property(x => x.Result));
            e.Property(x => x.Version).IsConcurrencyToken();
            e.ToTable(t => t.HasCheckConstraint("ck_execution_lifecycle", "lifecycle in ('preparing','admitted','dispatching','completed','not_executed','outcome_unknown')"));
        });
        b.Entity<AttemptRecord>(e =>
        {
            e.ToTable("attempts", "execution");
            e.HasKey(x => x.AttemptId);
            e.HasIndex(x => new { x.ExecutionId, x.AttemptNumber }).IsUnique();
        });
        b.Entity<ExecutionTransition>(e => { e.ToTable("transitions", "execution"); e.HasKey(x => x.TransitionId); e.HasIndex(x => x.ExecutionId); });
        b.Entity<CredentialLease>(e =>
        {
            e.ToTable("leases", "credential_lifecycle");
            e.HasKey(x => x.CleanupId);
            e.HasIndex(x => new { x.CleanupStatus, x.ExpiresAt });
        });
        b.Entity<BrokerAuditEvent>(e =>
        {
            e.ToTable("audit_events", "execution");
            e.HasKey(x => new { x.StreamId, x.Sequence });
            e.HasIndex(x => x.EventId).IsUnique();
            Json(e.Property(x => x.Body));
        });
        b.Entity<BrokerAuditHead>(e => { e.ToTable("audit_heads", "execution"); e.HasKey(x => x.StreamId); });

        foreach (var entity in b.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(string.Concat(property.Name.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString())));
            }
        }
    }

    private static void Json<T>(Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder<T> property) where T : JsonNode?
    {
        var converter = new ValueConverter<T, string>(v => v == null ? "null" : v.ToJsonString(null), v => (T)JsonNode.Parse(v, null, default)!);
        var comparer = new ValueComparer<T>(
            (a, c) => (a == null && c == null) || (a != null && c != null && a.ToJsonString(null) == c.ToJsonString(null)),
            v => v == null ? 0 : v.ToJsonString(null).GetHashCode(StringComparison.Ordinal),
            v => v == null ? v : (T)v.DeepClone());
        property.HasConversion(converter, comparer).HasColumnType("jsonb");
    }
}

internal sealed class DesignTimeFactory : IDesignTimeDbContextFactory<BrokerDbContext>
{
    public BrokerDbContext CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<BrokerDbContext>()
        .UseNpgsql("Host=design-time-only;Database=mcp_governance", o => o.MigrationsHistoryTable("__ef_migrations_history", "execution"))
        .Options);
}

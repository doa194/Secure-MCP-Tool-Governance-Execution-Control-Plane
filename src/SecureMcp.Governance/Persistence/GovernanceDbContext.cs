// EF Core mapping for Governance-owned schemas. One context covers the co-located modules, but each
// module maps into its own schema (registry, policy, delegation, approval, governance) so ownership and
// database grants stay explicit. Broker-owned tables are never mapped here.
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace SecureMcp.Governance.Persistence;

public sealed class GovernanceDbContext(DbContextOptions<GovernanceDbContext> options) : DbContext(options)
{
    public DbSet<RegisteredServer> Servers => Set<RegisteredServer>();
    public DbSet<RegisteredTool> Tools => Set<RegisteredTool>();
    public DbSet<ToolRevision> ToolRevisions => Set<ToolRevision>();
    public DbSet<ToolObservation> ToolObservations => Set<ToolObservation>();
    public DbSet<TrustTransition> TrustTransitions => Set<TrustTransition>();
    public DbSet<ProtectedResource> Resources => Set<ProtectedResource>();
    public DbSet<RegisteredClient> Clients => Set<RegisteredClient>();
    public DbSet<CredentialProfile> CredentialProfiles => Set<CredentialProfile>();
    public DbSet<PolicyRelease> PolicyReleases => Set<PolicyRelease>();
    public DbSet<PolicyActivation> PolicyActivations => Set<PolicyActivation>();
    public DbSet<SecurityGate> Gates => Set<SecurityGate>();
    public DbSet<PolicyDecisionRecord> PolicyDecisions => Set<PolicyDecisionRecord>();
    public DbSet<DelegationGrant> Delegations => Set<DelegationGrant>();
    public DbSet<Invocation> Invocations => Set<Invocation>();
    public DbSet<ApprovalRequest> Approvals => Set<ApprovalRequest>();
    public DbSet<ApprovalDecision> ApprovalDecisions => Set<ApprovalDecision>();
    public DbSet<ExecutionAuthority> Authorities => Set<ExecutionAuthority>();
    public DbSet<DispatchCommitment> Commitments => Set<DispatchCommitment>();
    public DbSet<ClarificationInteraction> Interactions => Set<ClarificationInteraction>();
    public DbSet<AuditEventRecord> AuditEvents => Set<AuditEventRecord>();
    public DbSet<AuditHeadRecord> AuditHeads => Set<AuditHeadRecord>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<RegisteredServer>(e =>
        {
            e.ToTable("servers", "registry");
            e.HasKey(x => x.ServerId);
            e.Property(x => x.ServerId).HasMaxLength(80);
            e.Property(x => x.Endpoint).HasMaxLength(300);
        });
        b.Entity<RegisteredTool>(e =>
        {
            e.ToTable("tools", "registry");
            e.HasKey(x => x.ToolId);
            e.HasIndex(x => x.ExposedName).IsUnique();
            e.Property(x => x.Version).IsConcurrencyToken();
        });
        b.Entity<ToolRevision>(e =>
        {
            e.ToTable("tool_revisions", "registry");
            e.HasKey(x => new { x.ToolId, x.Revision });
            Json(e.Property(x => x.InputSchema));
            Json(e.Property(x => x.OutputSchema));
            Json(e.Property(x => x.ArgumentMapping));
            Json(e.Property(x => x.ResultProjection));
            e.ToTable(t => t.HasCheckConstraint("ck_tool_revision_trust", "trust_state in ('candidate','trusted','quarantined','rejected','retired')"));
        });
        b.Entity<ToolObservation>(e => { e.ToTable("tool_observations", "registry"); e.HasKey(x => x.ObservationId); });
        b.Entity<TrustTransition>(e => { e.ToTable("trust_transitions", "registry"); e.HasKey(x => x.TransitionId); e.HasIndex(x => x.ToolId); });
        b.Entity<ProtectedResource>(e => { e.ToTable("resources", "registry"); e.HasKey(x => x.ResourceId); });
        b.Entity<RegisteredClient>(e => { e.ToTable("clients", "registry"); e.HasKey(x => x.ClientId); });
        b.Entity<CredentialProfile>(e => { e.ToTable("credential_profiles", "registry"); e.HasKey(x => x.ProfileId); });

        b.Entity<PolicyRelease>(e => { e.ToTable("releases", "policy"); e.HasKey(x => x.Revision); });
        b.Entity<PolicyActivation>(e => { e.ToTable("activations", "policy"); e.HasKey(x => x.ActivationId); });
        b.Entity<SecurityGate>(e => { e.ToTable("security_gate", "policy"); e.HasKey(x => x.GateId); });
        b.Entity<PolicyDecisionRecord>(e =>
        {
            e.ToTable("decisions", "policy");
            e.HasKey(x => x.DecisionId);
            e.HasIndex(x => x.InvocationId);
            Json(e.Property(x => x.ReasonCodes));
            Json(e.Property(x => x.Obligations));
        });

        b.Entity<DelegationGrant>(e =>
        {
            e.ToTable("grants", "delegation");
            e.HasKey(x => x.GrantId);
            e.HasIndex(x => new { x.Issuer, x.Subject, x.ClientId, x.Status });
            Json(e.Property(x => x.AllowedTools));
            Json(e.Property(x => x.AllowedEnvironments));
            e.Property(x => x.Version).IsConcurrencyToken();
            e.ToTable(t => t.HasCheckConstraint("ck_grant_status", "status in ('active','revoked','expired','closed')"));
        });

        b.Entity<Invocation>(e =>
        {
            e.ToTable("invocations", "governance");
            e.HasKey(x => x.InvocationId);
            e.HasIndex(x => x.TaskId).IsUnique();
            // Submission keys deduplicate retries of the same request from the same initiator only.
            e.HasIndex(x => new { x.InitiatorIssuer, x.InitiatorSubject, x.ClientId, x.SubmissionKey }).IsUnique().HasFilter("submission_key IS NOT NULL");
            e.HasIndex(x => x.State);
            Json(e.Property(x => x.Intent));
            Json(e.Property(x => x.Result));
            e.Property(x => x.Version).IsConcurrencyToken();
        });
        b.Entity<ApprovalRequest>(e =>
        {
            e.ToTable("requests", "approval");
            e.HasKey(x => x.ApprovalId);
            e.HasIndex(x => x.InvocationId).IsUnique();
            e.HasIndex(x => new { x.State, x.ReviewDeadline });
            e.Property(x => x.Version).IsConcurrencyToken();
            e.ToTable(t => t.HasCheckConstraint("ck_approval_state", "state in ('pending','approved','rejected','expired','invalidated')"));
        });
        b.Entity<ApprovalDecision>(e =>
        {
            e.ToTable("decisions", "approval");
            e.HasKey(x => x.DecisionRecordId);
            // V1 has exactly one human decision per review.
            e.HasIndex(x => x.ApprovalId).IsUnique();
        });
        b.Entity<ExecutionAuthority>(e =>
        {
            e.ToTable("execution_authorities", "governance");
            e.HasKey(x => x.AuthorityId);
            e.HasIndex(x => x.InvocationId);
            // At most one usable authority per invocation and one admitted execution per invocation.
            e.HasIndex(x => x.InvocationId).IsUnique().HasFilter("state = 'available'").HasDatabaseName("ux_authority_one_available");
            e.HasIndex(x => x.InvocationId).IsUnique().HasFilter("state = 'consumed'").HasDatabaseName("ux_authority_one_consumed");
            e.HasIndex(x => x.ExecutionId).IsUnique().HasFilter("execution_id IS NOT NULL");
            Json(e.Property(x => x.Obligations));
            e.Property(x => x.Version).IsConcurrencyToken();
            e.ToTable(t => t.HasCheckConstraint("ck_authority_state", "state in ('available','consumed','expired','invalidated')"));
        });
        b.Entity<DispatchCommitment>(e =>
        {
            e.ToTable("dispatch_commitments", "governance");
            e.HasKey(x => x.AttemptId);
            e.HasIndex(x => x.ExecutionId);
        });
        b.Entity<ClarificationInteraction>(e =>
        {
            e.ToTable("interactions", "governance");
            e.HasKey(x => x.InteractionId);
            Json(e.Property(x => x.OfferedValues));
            Json(e.Property(x => x.Arguments));
        });
        b.Entity<AuditEventRecord>(e =>
        {
            e.ToTable("audit_events", "governance");
            e.HasKey(x => new { x.StreamId, x.Sequence });
            e.HasIndex(x => x.EventId).IsUnique();
            Json(e.Property(x => x.Body));
        });
        b.Entity<AuditHeadRecord>(e => { e.ToTable("audit_heads", "governance"); e.HasKey(x => x.StreamId); });

        // snake_case column names keep raw SQL readable and match the grants script.
        foreach (var entity in b.Model.GetEntityTypes())
        {
            foreach (var property in entity.GetProperties())
            {
                property.SetColumnName(SnakeCase(property.Name));
            }
        }
    }

    internal static string SnakeCase(string name) =>
        string.Concat(name.Select((c, i) => i > 0 && char.IsUpper(c) ? "_" + char.ToLowerInvariant(c) : char.ToLowerInvariant(c).ToString()));

    private static void Json<T>(Microsoft.EntityFrameworkCore.Metadata.Builders.PropertyBuilder<T> property) where T : JsonNode?
    {
        var converter = new ValueConverter<T, string>(
            v => v == null ? "null" : v.ToJsonString(null),
            v => (T)JsonNode.Parse(v, null, default)!);
        var comparer = new ValueComparer<T>(
            (a, c) => (a == null && c == null) || (a != null && c != null && a.ToJsonString(null) == c.ToJsonString(null)),
            v => v == null ? 0 : v.ToJsonString(null).GetHashCode(StringComparison.Ordinal),
            v => v == null ? v : (T)v.DeepClone());
        property.HasConversion(converter, comparer).HasColumnType("jsonb");
    }
}

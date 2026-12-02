// Arranges realistic Governance state for the integration tests: the reviewed registry document is
// provisioned through the real administration workflow, then (as a fixture shortcut standing in for the
// Broker observation + human trust approval) the capabilities are marked trusted/enabled and the security
// gate is opened for a known policy revision. Invocations and authorities are created with real intents.
using System.Text.Json.Nodes;
using Microsoft.Extensions.Time.Testing;
using SecureMcp.Contracts.Intent;
using SecureMcp.Governance.Modules.Administration;
using SecureMcp.Governance.Modules.Gate;
using SecureMcp.Governance.Persistence;

namespace SecureMcp.IntegrationTests;

public static class GovernanceSeed
{
    public const string PolicyRevision = "r-integration";
    private static readonly SemaphoreSlim Once = new(1, 1);
    private static bool _done;

    public static async Task EnsureRegistryAsync(PostgresFixture pg)
    {
        await Once.WaitAsync();
        try
        {
            if (_done)
            {
                return;
            }
            await using var db = pg.GovernanceRuntime();
            var time = TimeProvider.System;
            var admin = new RegistryAdministration(db, new SecurityGateService(db, time), new GovernanceAudit(db, time), null!,
                new RegistryProvisioningOptions { DocumentPath = Path.Combine(AppContext.BaseDirectory, "Fixtures", "registry.json") }, time);
            await admin.ProvisionAsync("integration-test", CancellationToken.None);
            await pg.ExecuteAsSuperuserAsync($"""
                UPDATE registry.tool_revisions SET trust_state = 'trusted', expected_upstream_digest = 'sha256:observed';
                UPDATE registry.tools SET enabled = true, active_revision = 1;
                UPDATE registry.servers SET enrollment_state = 'enrolled';
                UPDATE policy.security_gate SET state = 'open', required_policy_revision = '{PolicyRevision}', generation = generation + 1;
                """);
            _done = true;
        }
        finally
        {
            Once.Release();
        }
    }

    // Creates a dispatched-ready invocation plus an available authority bound to the same intent digest.
    public static async Task<(Invocation Invocation, ExecutionAuthority Authority)> AuthorityAsync(PostgresFixture pg, DateTimeOffset now, TimeSpan lifetime)
    {
        var invocationId = Guid.NewGuid();
        var intent = new OperationIntentV1(invocationId,
            new IntentCapability("tool-ops-restart", "operations.restart_workload", 1, "sha256:contract"),
            new IntentRoute("operations-mcp", "restart_workload", "operations-invoke"),
            new IntentTarget("staging-payments", "staging", "standard"),
            new JsonObject { ["workloadId"] = "staging-payments", ["gracePeriodSeconds"] = 5 },
            new JsonObject { ["target"] = "staging-payments", ["grace"] = 5 },
            new IntentInitiator("https://issuer", "user-" + invocationId.ToString("N")[..8], "mcp-test-client", null));
        var digest = intent.ComputeDigest();
        var invocation = new Invocation
        {
            InvocationId = invocationId, RequestFingerprint = "fp-" + invocationId, ToolId = "tool-ops-restart", ExposedName = "operations.restart_workload",
            ContractRevision = 1, Intent = intent.ToCanonicalNode(), IntentDigest = digest, InitiatorIssuer = "https://issuer",
            InitiatorSubject = intent.Initiator.Subject, ClientId = "mcp-test-client", ResourceId = "staging-payments", EffectiveRisk = "medium",
            State = "authorized", Outcome = "accepted", StatusMessage = "test", CreatedAt = now, UpdatedAt = now,
        };
        var authority = new ExecutionAuthority
        {
            AuthorityId = Guid.NewGuid(), InvocationId = invocationId, IntentDigest = digest, DecisionId = Guid.NewGuid(), PolicyRevision = PolicyRevision,
            IntendedRecipient = "execution-broker", State = "available", IssuedAt = now, ExpiresAt = now + lifetime,
        };
        await using var db = pg.GovernanceRuntime();
        db.Invocations.Add(invocation);
        db.Authorities.Add(authority);
        await db.SaveChangesAsync();
        return (invocation, authority);
    }

    public static FakeTimeProvider Clock() => new(DateTimeOffset.UtcNow);
}

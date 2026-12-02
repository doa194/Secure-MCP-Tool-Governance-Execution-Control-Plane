// Generated EF Core migration (reviewed): creates the Governance-owned tables (registry, policy, delegation,
// approval, governance schemas). Grants, the security gate seed and audit functions follow in SecurityObjects.
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureMcp.Governance.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialGovernance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "policy");

            migrationBuilder.EnsureSchema(
                name: "governance");

            migrationBuilder.EnsureSchema(
                name: "registry");

            migrationBuilder.EnsureSchema(
                name: "approval");

            migrationBuilder.EnsureSchema(
                name: "delegation");

            migrationBuilder.CreateTable(
                name: "activations",
                schema: "policy",
                columns: table => new
                {
                    activation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    revision = table.Column<string>(type: "text", nullable: false),
                    action = table.Column<string>(type: "text", nullable: false),
                    actor = table.Column<string>(type: "text", nullable: false),
                    observed_revision = table.Column<string>(type: "text", nullable: true),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_activations", x => x.activation_id);
                });

            migrationBuilder.CreateTable(
                name: "audit_events",
                schema: "governance",
                columns: table => new
                {
                    stream_id = table.Column<string>(type: "text", nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false),
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    event_type = table.Column<string>(type: "text", nullable: false),
                    occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    recorded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    body = table.Column<string>(type: "jsonb", nullable: false),
                    previous_hash = table.Column<string>(type: "text", nullable: false),
                    event_hash = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_events", x => new { x.stream_id, x.sequence });
                });

            migrationBuilder.CreateTable(
                name: "audit_heads",
                schema: "governance",
                columns: table => new
                {
                    stream_id = table.Column<string>(type: "text", nullable: false),
                    sequence = table.Column<long>(type: "bigint", nullable: false),
                    head_hash = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_heads", x => x.stream_id);
                });

            migrationBuilder.CreateTable(
                name: "clients",
                schema: "registry",
                columns: table => new
                {
                    client_id = table.Column<string>(type: "text", nullable: false),
                    kind = table.Column<string>(type: "text", nullable: false),
                    agent_id = table.Column<string>(type: "text", nullable: true),
                    enabled = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clients", x => x.client_id);
                });

            migrationBuilder.CreateTable(
                name: "credential_profiles",
                schema: "registry",
                columns: table => new
                {
                    profile_id = table.Column<string>(type: "text", nullable: false),
                    credential_type = table.Column<string>(type: "text", nullable: false),
                    secret_reference = table.Column<string>(type: "text", nullable: false),
                    intended_recipient = table.Column<string>(type: "text", nullable: false),
                    allowed_environment = table.Column<string>(type: "text", nullable: false),
                    acquisition_mode = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_credential_profiles", x => x.profile_id);
                });

            migrationBuilder.CreateTable(
                name: "decisions",
                schema: "approval",
                columns: table => new
                {
                    decision_record_id = table.Column<Guid>(type: "uuid", nullable: false),
                    approval_id = table.Column<Guid>(type: "uuid", nullable: false),
                    reviewer_issuer = table.Column<string>(type: "text", nullable: false),
                    reviewer_subject = table.Column<string>(type: "text", nullable: false),
                    decision = table.Column<string>(type: "text", nullable: false),
                    reviewed_digest = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    eligibility_decision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    decided_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_decisions", x => x.decision_record_id);
                });

            migrationBuilder.CreateTable(
                name: "decisions",
                schema: "policy",
                columns: table => new
                {
                    decision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invocation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    effective_risk = table.Column<string>(type: "text", nullable: true),
                    policy_revision = table.Column<string>(type: "text", nullable: true),
                    reason_codes = table.Column<string>(type: "jsonb", nullable: false),
                    obligations = table.Column<string>(type: "jsonb", nullable: false),
                    subject_ref = table.Column<string>(type: "text", nullable: false),
                    evaluated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_decisions1", x => x.decision_id);
                });

            migrationBuilder.CreateTable(
                name: "dispatch_commitments",
                schema: "governance",
                columns: table => new
                {
                    attempt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    authority_id = table.Column<Guid>(type: "uuid", nullable: false),
                    security_generation = table.Column<long>(type: "bigint", nullable: false),
                    committed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_dispatch_commitments", x => x.attempt_id);
                });

            migrationBuilder.CreateTable(
                name: "execution_authorities",
                schema: "governance",
                columns: table => new
                {
                    authority_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invocation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    intent_digest = table.Column<string>(type: "text", nullable: false),
                    approval_id = table.Column<Guid>(type: "uuid", nullable: true),
                    decision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    policy_revision = table.Column<string>(type: "text", nullable: false),
                    intended_recipient = table.Column<string>(type: "text", nullable: false),
                    obligations = table.Column<string>(type: "jsonb", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: true),
                    consumed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    security_generation = table.Column<long>(type: "bigint", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_execution_authorities", x => x.authority_id);
                    table.CheckConstraint("ck_authority_state", "state in ('available','consumed','expired','invalidated')");
                });

            migrationBuilder.CreateTable(
                name: "grants",
                schema: "delegation",
                columns: table => new
                {
                    grant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    issuer = table.Column<string>(type: "text", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: false),
                    client_id = table.Column<string>(type: "text", nullable: false),
                    purpose = table.Column<string>(type: "text", nullable: false),
                    allowed_tools = table.Column<string>(type: "jsonb", nullable: false),
                    allowed_environments = table.Column<string>(type: "jsonb", nullable: false),
                    max_risk = table.Column<string>(type: "text", nullable: false),
                    status = table.Column<string>(type: "text", nullable: false),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    revoked_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revoked_by = table.Column<string>(type: "text", nullable: true),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_grants", x => x.grant_id);
                    table.CheckConstraint("ck_grant_status", "status in ('active','revoked','expired','closed')");
                });

            migrationBuilder.CreateTable(
                name: "interactions",
                schema: "governance",
                columns: table => new
                {
                    interaction_id = table.Column<string>(type: "text", nullable: false),
                    issuer = table.Column<string>(type: "text", nullable: false),
                    subject = table.Column<string>(type: "text", nullable: false),
                    client_id = table.Column<string>(type: "text", nullable: false),
                    tool_id = table.Column<string>(type: "text", nullable: false),
                    field_name = table.Column<string>(type: "text", nullable: false),
                    offered_values = table.Column<string>(type: "jsonb", nullable: false),
                    arguments = table.Column<string>(type: "jsonb", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_interactions", x => x.interaction_id);
                });

            migrationBuilder.CreateTable(
                name: "invocations",
                schema: "governance",
                columns: table => new
                {
                    invocation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    task_id = table.Column<string>(type: "text", nullable: true),
                    submission_key = table.Column<string>(type: "text", nullable: true),
                    request_fingerprint = table.Column<string>(type: "text", nullable: false),
                    tool_id = table.Column<string>(type: "text", nullable: false),
                    exposed_name = table.Column<string>(type: "text", nullable: false),
                    contract_revision = table.Column<int>(type: "integer", nullable: false),
                    intent = table.Column<string>(type: "jsonb", nullable: false),
                    intent_digest = table.Column<string>(type: "text", nullable: false),
                    initiator_issuer = table.Column<string>(type: "text", nullable: false),
                    initiator_subject = table.Column<string>(type: "text", nullable: false),
                    client_id = table.Column<string>(type: "text", nullable: false),
                    delegation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    resource_id = table.Column<string>(type: "text", nullable: false),
                    effective_risk = table.Column<string>(type: "text", nullable: false),
                    decision_id = table.Column<Guid>(type: "uuid", nullable: true),
                    state = table.Column<string>(type: "text", nullable: false),
                    outcome = table.Column<string>(type: "text", nullable: false),
                    status_message = table.Column<string>(type: "text", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: true),
                    effect = table.Column<string>(type: "text", nullable: true),
                    result = table.Column<string>(type: "jsonb", nullable: true),
                    result_is_error = table.Column<bool>(type: "boolean", nullable: false),
                    task_requested = table.Column<bool>(type: "boolean", nullable: false),
                    cancellation_requested = table.Column<bool>(type: "boolean", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_invocations", x => x.invocation_id);
                });

            migrationBuilder.CreateTable(
                name: "releases",
                schema: "policy",
                columns: table => new
                {
                    revision = table.Column<string>(type: "text", nullable: false),
                    artifact_digest = table.Column<string>(type: "text", nullable: false),
                    source_reference = table.Column<string>(type: "text", nullable: false),
                    contract_version = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_releases", x => x.revision);
                });

            migrationBuilder.CreateTable(
                name: "requests",
                schema: "approval",
                columns: table => new
                {
                    approval_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invocation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    intent_digest = table.Column<string>(type: "text", nullable: false),
                    decision_id = table.Column<Guid>(type: "uuid", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    requester_issuer = table.Column<string>(type: "text", nullable: false),
                    requester_subject = table.Column<string>(type: "text", nullable: false),
                    effective_risk = table.Column<string>(type: "text", nullable: false),
                    review_deadline = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    usable_until = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_requests", x => x.approval_id);
                    table.CheckConstraint("ck_approval_state", "state in ('pending','approved','rejected','expired','invalidated')");
                });

            migrationBuilder.CreateTable(
                name: "resources",
                schema: "registry",
                columns: table => new
                {
                    resource_id = table.Column<string>(type: "text", nullable: false),
                    resource_kind = table.Column<string>(type: "text", nullable: false),
                    display_name = table.Column<string>(type: "text", nullable: false),
                    environment = table.Column<string>(type: "text", nullable: false),
                    criticality = table.Column<string>(type: "text", nullable: false),
                    active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_resources", x => x.resource_id);
                });

            migrationBuilder.CreateTable(
                name: "security_gate",
                schema: "policy",
                columns: table => new
                {
                    gate_id = table.Column<string>(type: "text", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false),
                    required_policy_revision = table.Column<string>(type: "text", nullable: true),
                    reason = table.Column<string>(type: "text", nullable: true),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_security_gate", x => x.gate_id);
                });

            migrationBuilder.CreateTable(
                name: "servers",
                schema: "registry",
                columns: table => new
                {
                    server_id = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    display_name = table.Column<string>(type: "text", nullable: false),
                    endpoint = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    enrollment_state = table.Column<string>(type: "text", nullable: false),
                    metadata_credential_profile_id = table.Column<string>(type: "text", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_servers", x => x.server_id);
                });

            migrationBuilder.CreateTable(
                name: "tool_observations",
                schema: "registry",
                columns: table => new
                {
                    observation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    server_id = table.Column<string>(type: "text", nullable: false),
                    upstream_name = table.Column<string>(type: "text", nullable: false),
                    observed_digest = table.Column<string>(type: "text", nullable: false),
                    classification = table.Column<string>(type: "text", nullable: false),
                    observed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tool_observations", x => x.observation_id);
                });

            migrationBuilder.CreateTable(
                name: "tool_revisions",
                schema: "registry",
                columns: table => new
                {
                    tool_id = table.Column<string>(type: "text", nullable: false),
                    revision = table.Column<int>(type: "integer", nullable: false),
                    upstream_name = table.Column<string>(type: "text", nullable: false),
                    title = table.Column<string>(type: "text", nullable: true),
                    description = table.Column<string>(type: "text", nullable: false),
                    input_schema = table.Column<string>(type: "jsonb", nullable: false),
                    output_schema = table.Column<string>(type: "jsonb", nullable: true),
                    argument_mapping = table.Column<string>(type: "jsonb", nullable: false),
                    resource_argument = table.Column<string>(type: "text", nullable: true),
                    resource_kind = table.Column<string>(type: "text", nullable: false),
                    baseline_risk = table.Column<string>(type: "text", nullable: false),
                    effect_class = table.Column<string>(type: "text", nullable: false),
                    retry_safety = table.Column<string>(type: "text", nullable: false),
                    supports_deferred = table.Column<bool>(type: "boolean", nullable: false),
                    credential_profile_id = table.Column<string>(type: "text", nullable: false),
                    result_projection = table.Column<string>(type: "jsonb", nullable: false),
                    contract_digest = table.Column<string>(type: "text", nullable: false),
                    expected_upstream_digest = table.Column<string>(type: "text", nullable: true),
                    trust_state = table.Column<string>(type: "text", nullable: false),
                    approved_by = table.Column<string>(type: "text", nullable: true),
                    approved_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tool_revisions", x => new { x.tool_id, x.revision });
                    table.CheckConstraint("ck_tool_revision_trust", "trust_state in ('candidate','trusted','quarantined','rejected','retired')");
                });

            migrationBuilder.CreateTable(
                name: "tools",
                schema: "registry",
                columns: table => new
                {
                    tool_id = table.Column<string>(type: "text", nullable: false),
                    server_id = table.Column<string>(type: "text", nullable: false),
                    exposed_name = table.Column<string>(type: "text", nullable: false),
                    enabled = table.Column<bool>(type: "boolean", nullable: false),
                    active_revision = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tools", x => x.tool_id);
                });

            migrationBuilder.CreateTable(
                name: "trust_transitions",
                schema: "registry",
                columns: table => new
                {
                    transition_id = table.Column<Guid>(type: "uuid", nullable: false),
                    tool_id = table.Column<string>(type: "text", nullable: false),
                    revision = table.Column<int>(type: "integer", nullable: true),
                    action = table.Column<string>(type: "text", nullable: false),
                    from_state = table.Column<string>(type: "text", nullable: false),
                    to_state = table.Column<string>(type: "text", nullable: false),
                    actor = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trust_transitions", x => x.transition_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_audit_events_event_id",
                schema: "governance",
                table: "audit_events",
                column: "event_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_decisions_approval_id",
                schema: "approval",
                table: "decisions",
                column: "approval_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_decisions_invocation_id",
                schema: "policy",
                table: "decisions",
                column: "invocation_id");

            migrationBuilder.CreateIndex(
                name: "IX_dispatch_commitments_execution_id",
                schema: "governance",
                table: "dispatch_commitments",
                column: "execution_id");

            migrationBuilder.CreateIndex(
                name: "IX_execution_authorities_execution_id",
                schema: "governance",
                table: "execution_authorities",
                column: "execution_id",
                unique: true,
                filter: "execution_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ux_authority_one_consumed",
                schema: "governance",
                table: "execution_authorities",
                column: "invocation_id",
                unique: true,
                filter: "state = 'consumed'");

            migrationBuilder.CreateIndex(
                name: "IX_grants_issuer_subject_client_id_status",
                schema: "delegation",
                table: "grants",
                columns: new[] { "issuer", "subject", "client_id", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_invocations_initiator_issuer_initiator_subject_client_id_su~",
                schema: "governance",
                table: "invocations",
                columns: new[] { "initiator_issuer", "initiator_subject", "client_id", "submission_key" },
                unique: true,
                filter: "submission_key IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_invocations_state",
                schema: "governance",
                table: "invocations",
                column: "state");

            migrationBuilder.CreateIndex(
                name: "IX_invocations_task_id",
                schema: "governance",
                table: "invocations",
                column: "task_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_requests_invocation_id",
                schema: "approval",
                table: "requests",
                column: "invocation_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_requests_state_review_deadline",
                schema: "approval",
                table: "requests",
                columns: new[] { "state", "review_deadline" });

            migrationBuilder.CreateIndex(
                name: "IX_tools_exposed_name",
                schema: "registry",
                table: "tools",
                column: "exposed_name",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_trust_transitions_tool_id",
                schema: "registry",
                table: "trust_transitions",
                column: "tool_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "activations",
                schema: "policy");

            migrationBuilder.DropTable(
                name: "audit_events",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "audit_heads",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "clients",
                schema: "registry");

            migrationBuilder.DropTable(
                name: "credential_profiles",
                schema: "registry");

            migrationBuilder.DropTable(
                name: "decisions",
                schema: "approval");

            migrationBuilder.DropTable(
                name: "decisions",
                schema: "policy");

            migrationBuilder.DropTable(
                name: "dispatch_commitments",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "execution_authorities",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "grants",
                schema: "delegation");

            migrationBuilder.DropTable(
                name: "interactions",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "invocations",
                schema: "governance");

            migrationBuilder.DropTable(
                name: "releases",
                schema: "policy");

            migrationBuilder.DropTable(
                name: "requests",
                schema: "approval");

            migrationBuilder.DropTable(
                name: "resources",
                schema: "registry");

            migrationBuilder.DropTable(
                name: "security_gate",
                schema: "policy");

            migrationBuilder.DropTable(
                name: "servers",
                schema: "registry");

            migrationBuilder.DropTable(
                name: "tool_observations",
                schema: "registry");

            migrationBuilder.DropTable(
                name: "tool_revisions",
                schema: "registry");

            migrationBuilder.DropTable(
                name: "tools",
                schema: "registry");

            migrationBuilder.DropTable(
                name: "trust_transitions",
                schema: "registry");
        }
    }
}

// Generated EF Core migration (reviewed): creates the Broker-owned tables in the execution and
// credential_lifecycle schemas. Grants and the audit-append function follow in BrokerSecurityObjects.
using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SecureMcp.Broker.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class InitialBroker : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "execution");

            migrationBuilder.EnsureSchema(
                name: "credential_lifecycle");

            migrationBuilder.CreateTable(
                name: "attempts",
                schema: "execution",
                columns: table => new
                {
                    attempt_id = table.Column<Guid>(type: "uuid", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    attempt_number = table.Column<int>(type: "integer", nullable: false),
                    work_generation = table.Column<long>(type: "bigint", nullable: false),
                    state = table.Column<string>(type: "text", nullable: false),
                    prepared_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    committed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    responded_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    outcome = table.Column<string>(type: "text", nullable: true),
                    error_category = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attempts", x => x.attempt_id);
                });

            migrationBuilder.CreateTable(
                name: "audit_events",
                schema: "execution",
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
                schema: "execution",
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
                name: "executions",
                schema: "execution",
                columns: table => new
                {
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    authority_id = table.Column<Guid>(type: "uuid", nullable: false),
                    invocation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    intent_digest = table.Column<string>(type: "text", nullable: false),
                    server_id = table.Column<string>(type: "text", nullable: false),
                    upstream_tool = table.Column<string>(type: "text", nullable: false),
                    retry_safety = table.Column<string>(type: "text", nullable: false),
                    lifecycle = table.Column<string>(type: "text", nullable: false),
                    effect = table.Column<string>(type: "text", nullable: false),
                    result_disposition = table.Column<string>(type: "text", nullable: false),
                    result = table.Column<string>(type: "jsonb", nullable: true),
                    reason_code = table.Column<string>(type: "text", nullable: true),
                    cleanup_status = table.Column<string>(type: "text", nullable: false),
                    worker_id = table.Column<string>(type: "text", nullable: true),
                    work_generation = table.Column<long>(type: "bigint", nullable: false),
                    lease_expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    cancellation_requested = table.Column<bool>(type: "boolean", nullable: false),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_executions", x => x.execution_id);
                    table.CheckConstraint("ck_execution_lifecycle", "lifecycle in ('preparing','admitted','dispatching','completed','not_executed','outcome_unknown')");
                });

            migrationBuilder.CreateTable(
                name: "leases",
                schema: "credential_lifecycle",
                columns: table => new
                {
                    cleanup_id = table.Column<Guid>(type: "uuid", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    profile_id = table.Column<string>(type: "text", nullable: false),
                    lease_id = table.Column<string>(type: "text", nullable: false),
                    issued_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    cleanup_status = table.Column<string>(type: "text", nullable: false),
                    cleanup_attempts = table.Column<int>(type: "integer", nullable: false),
                    last_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_leases", x => x.cleanup_id);
                });

            migrationBuilder.CreateTable(
                name: "transitions",
                schema: "execution",
                columns: table => new
                {
                    transition_id = table.Column<Guid>(type: "uuid", nullable: false),
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_state = table.Column<string>(type: "text", nullable: false),
                    to_state = table.Column<string>(type: "text", nullable: false),
                    reason = table.Column<string>(type: "text", nullable: true),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_transitions", x => x.transition_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_attempts_execution_id_attempt_number",
                schema: "execution",
                table: "attempts",
                columns: new[] { "execution_id", "attempt_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_audit_events_event_id",
                schema: "execution",
                table: "audit_events",
                column: "event_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_executions_authority_id",
                schema: "execution",
                table: "executions",
                column: "authority_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_executions_invocation_id",
                schema: "execution",
                table: "executions",
                column: "invocation_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_executions_lifecycle_lease_expires_at",
                schema: "execution",
                table: "executions",
                columns: new[] { "lifecycle", "lease_expires_at" });

            migrationBuilder.CreateIndex(
                name: "IX_leases_cleanup_status_expires_at",
                schema: "credential_lifecycle",
                table: "leases",
                columns: new[] { "cleanup_status", "expires_at" });

            migrationBuilder.CreateIndex(
                name: "IX_transitions_execution_id",
                schema: "execution",
                table: "transitions",
                column: "execution_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "attempts",
                schema: "execution");

            migrationBuilder.DropTable(
                name: "audit_events",
                schema: "execution");

            migrationBuilder.DropTable(
                name: "audit_heads",
                schema: "execution");

            migrationBuilder.DropTable(
                name: "executions",
                schema: "execution");

            migrationBuilder.DropTable(
                name: "leases",
                schema: "credential_lifecycle");

            migrationBuilder.DropTable(
                name: "transitions",
                schema: "execution");
        }
    }
}

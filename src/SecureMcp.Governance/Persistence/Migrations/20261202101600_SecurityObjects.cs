// Security-relevant database objects that EF Core cannot model:
//  * the platform security gate row (starts CLOSED: nothing is admitted until a policy release is verified);
//  * the audit stream head and two SECURITY DEFINER functions, the ONLY way the runtime role can append
//    evidence (it has no INSERT/UPDATE/DELETE on audit tables);
//  * least-privilege grants for governance_runtime, including column-level UPDATE grants so immutable
//    data (bound intent, digests, initiator, review decisions, decision records) cannot be modified.
// Roles themselves are created by the PostgreSQL bootstrap script, not by migrations.
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SecureMcp.Governance.Persistence;

#nullable disable

namespace SecureMcp.Governance.Persistence.Migrations;

[DbContext(typeof(GovernanceDbContext))]
[Migration("20261202101600_SecurityObjects")]
public partial class SecurityObjects : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO policy.security_gate (gate_id, state, generation, required_policy_revision, reason, updated_at)
            VALUES ('platform', 'closed', 0, NULL, 'initial', now()) ON CONFLICT (gate_id) DO NOTHING;

            INSERT INTO governance.audit_heads (stream_id, sequence, head_hash)
            VALUES ('governance-audit', 0, 'sha256:0000000000000000000000000000000000000000000000000000000000000000')
            ON CONFLICT (stream_id) DO NOTHING;

            CREATE OR REPLACE FUNCTION governance.lock_audit_head(p_stream text)
            RETURNS TABLE(out_sequence bigint, out_head_hash text)
            LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog, governance AS $$
                SELECT sequence, head_hash FROM governance.audit_heads WHERE stream_id = p_stream FOR UPDATE;
            $$;

            CREATE OR REPLACE FUNCTION governance.append_audit_event(
                p_stream text, p_sequence bigint, p_event_id uuid, p_event_type text,
                p_occurred timestamptz, p_body jsonb, p_previous text, p_hash text)
            RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, governance AS $$
            DECLARE v_seq bigint; v_head text;
            BEGIN
                IF p_stream <> 'governance-audit' THEN
                    RAISE EXCEPTION 'producer may only append to its own stream';
                END IF;
                SELECT sequence, head_hash INTO v_seq, v_head FROM governance.audit_heads WHERE stream_id = p_stream FOR UPDATE;
                IF v_seq IS NULL OR v_seq + 1 <> p_sequence OR v_head <> p_previous THEN
                    RAISE EXCEPTION 'audit chain linkage violated';
                END IF;
                IF p_hash !~ '^sha256:[0-9a-f]{64}$' OR length(p_event_type) > 100 OR octet_length(p_body::text) > 16384 THEN
                    RAISE EXCEPTION 'invalid audit event';
                END IF;
                INSERT INTO governance.audit_events (stream_id, sequence, event_id, event_type, occurred_at, recorded_at, body, previous_hash, event_hash)
                VALUES (p_stream, p_sequence, p_event_id, p_event_type, p_occurred, clock_timestamp(), p_body, p_previous, p_hash);
                UPDATE governance.audit_heads SET sequence = p_sequence, head_hash = p_hash WHERE stream_id = p_stream;
            END $$;

            REVOKE ALL ON FUNCTION governance.lock_audit_head(text) FROM PUBLIC;
            REVOKE ALL ON FUNCTION governance.append_audit_event(text, bigint, uuid, text, timestamptz, jsonb, text, text) FROM PUBLIC;
            GRANT EXECUTE ON FUNCTION governance.lock_audit_head(text) TO governance_runtime;
            GRANT EXECUTE ON FUNCTION governance.append_audit_event(text, bigint, uuid, text, timestamptz, jsonb, text, text) TO governance_runtime;

            GRANT USAGE ON SCHEMA registry, policy, delegation, approval, governance TO governance_runtime;

            GRANT SELECT, INSERT, UPDATE ON registry.servers, registry.tools, registry.resources, registry.clients, registry.credential_profiles TO governance_runtime;
            GRANT SELECT, INSERT ON registry.tool_revisions, registry.tool_observations, registry.trust_transitions TO governance_runtime;
            GRANT UPDATE (trust_state, approved_by, approved_at, expected_upstream_digest) ON registry.tool_revisions TO governance_runtime;

            GRANT SELECT, INSERT ON policy.releases, policy.activations, policy.decisions TO governance_runtime;
            GRANT SELECT, UPDATE ON policy.security_gate TO governance_runtime;

            GRANT SELECT, INSERT ON delegation.grants TO governance_runtime;
            GRANT UPDATE (status, revoked_at, revoked_by, version) ON delegation.grants TO governance_runtime;

            GRANT SELECT, INSERT ON approval.requests, approval.decisions TO governance_runtime;
            GRANT UPDATE (state, usable_until, updated_at, version) ON approval.requests TO governance_runtime;

            GRANT SELECT, INSERT ON governance.invocations, governance.execution_authorities, governance.dispatch_commitments, governance.interactions TO governance_runtime;
            GRANT UPDATE (state, outcome, status_message, execution_id, effect, result, result_is_error, cancellation_requested, updated_at, version)
                ON governance.invocations TO governance_runtime;
            GRANT UPDATE (state, execution_id, consumed_at, version) ON governance.execution_authorities TO governance_runtime;
            GRANT UPDATE (state) ON governance.interactions TO governance_runtime;
            GRANT SELECT ON governance.audit_events, governance.audit_heads TO governance_runtime;

            GRANT USAGE ON SCHEMA governance TO evidence_reader;
            GRANT SELECT ON governance.audit_events, governance.audit_heads TO evidence_reader;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Security objects are not removed by a down migration; restoring a backup follows the
        // documented replay-safe recovery procedure instead.
    }
}

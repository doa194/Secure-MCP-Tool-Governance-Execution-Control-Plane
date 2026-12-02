// Broker security objects EF Core cannot model: the "broker-audit" stream head, SECURITY DEFINER append
// functions (the only way broker_runtime can add evidence) and least-privilege grants. broker_runtime has
// no access to any Governance schema, and no UPDATE/DELETE on audit tables.
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SecureMcp.Broker.Persistence;

#nullable disable

namespace SecureMcp.Broker.Persistence.Migrations;

[DbContext(typeof(BrokerDbContext))]
[Migration("20261202110000_BrokerSecurityObjects")]
public partial class BrokerSecurityObjects : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            INSERT INTO execution.audit_heads (stream_id, sequence, head_hash)
            VALUES ('broker-audit', 0, 'sha256:0000000000000000000000000000000000000000000000000000000000000000')
            ON CONFLICT (stream_id) DO NOTHING;

            CREATE OR REPLACE FUNCTION execution.lock_audit_head(p_stream text)
            RETURNS TABLE(out_sequence bigint, out_head_hash text)
            LANGUAGE sql SECURITY DEFINER SET search_path = pg_catalog, execution AS $$
                SELECT sequence, head_hash FROM execution.audit_heads WHERE stream_id = p_stream FOR UPDATE;
            $$;

            CREATE OR REPLACE FUNCTION execution.append_audit_event(
                p_stream text, p_sequence bigint, p_event_id uuid, p_event_type text,
                p_occurred timestamptz, p_body jsonb, p_previous text, p_hash text)
            RETURNS void LANGUAGE plpgsql SECURITY DEFINER SET search_path = pg_catalog, execution AS $$
            DECLARE v_seq bigint; v_head text;
            BEGIN
                IF p_stream <> 'broker-audit' THEN
                    RAISE EXCEPTION 'producer may only append to its own stream';
                END IF;
                SELECT sequence, head_hash INTO v_seq, v_head FROM execution.audit_heads WHERE stream_id = p_stream FOR UPDATE;
                IF v_seq IS NULL OR v_seq + 1 <> p_sequence OR v_head <> p_previous THEN
                    RAISE EXCEPTION 'audit chain linkage violated';
                END IF;
                IF p_hash !~ '^sha256:[0-9a-f]{64}$' OR length(p_event_type) > 100 OR octet_length(p_body::text) > 16384 THEN
                    RAISE EXCEPTION 'invalid audit event';
                END IF;
                INSERT INTO execution.audit_events (stream_id, sequence, event_id, event_type, occurred_at, recorded_at, body, previous_hash, event_hash)
                VALUES (p_stream, p_sequence, p_event_id, p_event_type, p_occurred, clock_timestamp(), p_body, p_previous, p_hash);
                UPDATE execution.audit_heads SET sequence = p_sequence, head_hash = p_hash WHERE stream_id = p_stream;
            END $$;

            REVOKE ALL ON FUNCTION execution.lock_audit_head(text) FROM PUBLIC;
            REVOKE ALL ON FUNCTION execution.append_audit_event(text, bigint, uuid, text, timestamptz, jsonb, text, text) FROM PUBLIC;
            GRANT EXECUTE ON FUNCTION execution.lock_audit_head(text) TO broker_runtime;
            GRANT EXECUTE ON FUNCTION execution.append_audit_event(text, bigint, uuid, text, timestamptz, jsonb, text, text) TO broker_runtime;

            GRANT USAGE ON SCHEMA execution, credential_lifecycle TO broker_runtime;
            GRANT SELECT, INSERT, UPDATE ON execution.executions, execution.attempts, credential_lifecycle.leases TO broker_runtime;
            GRANT SELECT, INSERT ON execution.transitions TO broker_runtime;
            GRANT SELECT ON execution.audit_events, execution.audit_heads TO broker_runtime;

            GRANT USAGE ON SCHEMA execution TO evidence_reader;
            GRANT SELECT ON execution.audit_events, execution.audit_heads TO evidence_reader;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
    }
}

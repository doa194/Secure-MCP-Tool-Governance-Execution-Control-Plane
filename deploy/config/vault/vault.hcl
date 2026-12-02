# Vault server configuration (ADR-09.01 #4): persistent single-node integrated Raft storage, TLS with the
# project's local CA, no development mode. Unsealing is a manual operator step (Shamir keys are never
# stored in workload configuration). disable_mlock is set because integrated storage is used and the
# container is not granted IPC_LOCK; this is the documented recommendation for Raft and is recorded as a
# qualified hardening decision.
storage "raft" {
  path    = "/vault/file"
  node_id = "vault-1"
}

listener "tcp" {
  address       = "0.0.0.0:8200"
  tls_cert_file = "/vault/tls/tls.crt"
  tls_key_file  = "/vault/tls/tls.key"
  tls_min_version = "tls12"
  telemetry {
    # Prometheus scrapes /v1/sys/metrics over the dedicated scrape network only.
    unauthenticated_metrics_access = true
  }
}

telemetry {
  prometheus_retention_time = "60s"
  disable_hostname          = true
}

api_addr      = "https://vault:8200"
cluster_addr  = "https://vault:8201"
disable_mlock = true
ui            = false
log_format    = "json"

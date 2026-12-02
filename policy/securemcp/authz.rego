# OPA API authorization (OPA runs with --authentication=token --authorization=basic).
# Only Governance and Broker evaluation tokens may query decision documents under /v1/data/securemcp, the
# Prometheus scrape token may read /metrics, and /health is open for container health checks.
# Nothing may write policies or data through the API: activation happens only by loading a verified bundle.
# Token values are never in the bundle; only their SHA-256 hashes are supplied via OPA's environment.
package system.authz

import rego.v1

default allow := false

env := opa.runtime().env

evaluator_hashes := {h | some name in ["OPA_GOVERNANCE_TOKEN_SHA256", "OPA_BROKER_TOKEN_SHA256"]; h := env[name]; count(h) == 64}

allow if {
	input.method == "POST"
	input.path[0] == "v1"
	input.path[1] == "data"
	input.path[2] == "securemcp"
	crypto.sha256(input.identity) in evaluator_hashes
}

allow if {
	input.method == "GET"
	input.path == ["health"]
}

allow if {
	input.method == "GET"
	input.path == ["metrics"]
	count(env.OPA_METRICS_TOKEN_SHA256) == 64
	crypto.sha256(input.identity) == env.OPA_METRICS_TOKEN_SHA256
}

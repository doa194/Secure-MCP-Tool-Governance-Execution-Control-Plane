# Production considerations

> **In plain words:** this repository is a complete, tested platform that runs on **one computer** for
> development, learning and demonstration. The security design (separate decision and execution, single-use
> permissions, approvals bound to exact requests, hash-chained evidence) is the same one a production system
> would use. What is simplified is the surrounding operations: high availability, key custody, real users,
> real certificates, notifications and scale. This page separates the three clearly.

How to read the table:

* **Implemented now** — exists and is verified on the reference host ([verification-evidence.md](verification-evidence.md)).
* **Simplified for local use** — a deliberate shortcut that is acceptable on one developer machine.
* **Needed for production** — **not implemented**; what would have to change.

## 1. Area by area

| Area | Implemented now | Simplified for local use | Needed for production |
|---|---|---|---|
| Hosting | one Docker Compose project on one host; restart policies; health checks | no high availability, no multi-host networking | an orchestrator with redundant Gateway, Governance and Broker instances; multi-node PostgreSQL and Vault; health-based traffic management |
| Identity | Keycloak realm with roles, separate clients per audience, token exchange, device flow, service accounts, current-identity re-checks | synthetic users with generated passwords; no MFA; Keycloak's "full scope allowed" on some clients | corporate identity provider or federated Keycloak; MFA for reviewers and operators; session and token-lifetime policy; explicit role scope mappings |
| Secrets custody | Vault with manual Shamir unseal (3 shares, threshold 2), no standing root token, operator login through Keycloak | all three key shares in one operator file; the local CA key on disk | shares split across custodians or auto-unseal with an HSM/KMS; enterprise CA or managed PKI; automated certificate rotation |
| Downstream credentials | static API keys from Vault KV and dynamic database users created per execution and revoked after use | static operations API keys rotated by hand | short-lived credentials everywhere possible; rotation schedules |
| Policy | versioned, immutable bundle; verified activation behind the security gate; fail-closed interpretation; 18 policy tests | policy data lives in this repository; one person can author and activate | a review and signing pipeline for policy; separation of policy authors and activators |
| Approvals | API-based review with eligibility checks, deadlines and single decisions | no reviewer user interface; no notifications | a reviewer UI, notifications, escalation, quorum rules where required |
| Database | PostgreSQL 19 with owner/runtime role separation, TLS, append-only audit functions | single instance on Docker Desktop's virtual disk | managed or replicated PostgreSQL, connection pooling, tuned storage, archival or partitioning of audit tables |
| Audit | two hash chains, Ed25519-signed checkpoints, independent verifier, investigation endpoint | checkpoints signed on request; signing key on the host | scheduled checkpoints; external timestamping or write-once storage for checkpoints; retention rules |
| Backup and recovery | encrypted, signed, coordinated backups; isolated restore drill; replay-safe in-place restore with a recovery interlock | on demand only; backups and keys on the same disk; only the platform database restored automatically | scheduled backups to off-host storage; defined recovery-point and recovery-time objectives; regular drills; documented Keycloak and Vault recovery |
| Network | one purpose-specific internal network per connection (29 of 35 internal); loopback-only publication; egress-filtered agent | Docker bridge networks on a workstation | orchestrator network policies; ingress with TLS termination and a web application firewall; mutual TLS between services |
| Observability | traces, metrics, logs; 6 dashboards; 8 alerts; Grafana restricted to platform operators | telemetry ingestion and the Jaeger, Prometheus and Loki query APIs have no authentication; no alert notifications | authenticated telemetry ingestion; access control on trace and log queries; notification routing and on-call |
| Agent | one local model behind a deterministic controller, in an egress-filtered network | Ollama's whole HTTP API is reachable on its port from the agent network | a mediated inference endpoint that exposes only chat/generation; model provenance controls; larger evaluation sets |
| Performance | a measured profile on one host (about 4 governed reads per second at concurrency 4) | one user, small samples | load testing, capacity planning, service-level objectives |
| Supply chain | digest-pinned base images; central NuGet version pinning; one Dockerfile for all .NET services | images built locally | signed images, SBOMs, vulnerability scanning, reproducible builds |
| Operator tooling | `scripts/manage.py` on the host (bootstrap, backup, restore, checkpoints, scenarios) | runs with the operator's own Docker access | automation in a controlled pipeline with audited operator identities |

## 2. What would not need to change

These parts are designed to carry over as they are:

* the split between Gateway (protocol), Governance (decision) and Broker (execution);
* decision contract v1 and fail-closed interpretation of policy output;
* intent digests, single-use authorities, dispatch commitments and explicit `uncertain` outcomes;
* approvals bound to the exact request;
* append-only, hash-chained audit with independent verification;
* recovery mode after restore.

## 3. Scaling notes

The measured limits come from durable step-by-step state and one ordered audit chain per owner
([performance.md](performance.md)). Options for higher throughput, each with a trade-off:

| Option | Gain | Cost |
|---|---|---|
| faster storage and a tuned PostgreSQL | lower commit latency | infrastructure cost |
| several Gateway / Broker instances | more parallel work (both are stateless or claim work with leases) | an orchestrator |
| partitioned audit chains (for example per tenant) | parallel appends | verification and investigation become per partition |
| reuse of MCP connections to protected servers | less connection setup per call | shared connection state across operations |

None of these is implemented.

See [limitations-and-open-decisions.md](limitations-and-open-decisions.md) for open items that need an owner
decision.

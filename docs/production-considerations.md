# Production considerations

This repository is a complete, verified **local** deployment on one Docker host. This page separates what
is implemented, what is intentionally simplified for local use, and what would have to change before
production use. Nothing in the third column is implemented.

| Area | Implemented now | Simplified for local use | Needed for production |
|---|---|---|---|
| Hosting | single Docker Compose project on one host; restart policies | no high availability, no multi-host networking | orchestrator with redundant instances of Gateway, Governance and Broker; multi-node PostgreSQL and Vault; health-based traffic management |
| Identity | Keycloak realm with roles, clients, token exchange, device flow, service accounts | synthetic users with generated passwords; bootstrap admin account; no MFA | corporate identity provider or federated Keycloak, MFA for reviewers and operators, session and token-lifetime policy, removal of "full scope allowed" in favor of explicit role scope mappings |
| Secrets custody | Vault with manual Shamir unseal, no standing root token, operator JWT role | all three key shares in one operator file; local CA key on disk | key shares split across custodians or auto-unseal with an HSM/KMS; enterprise CA or managed PKI; certificate rotation automation |
| Credentials | KV static keys and dynamic database credentials issued per execution | static operations API keys rotated manually | broader use of dynamic or short-lived credentials; rotation schedules |
| Policy | versioned bundle, verified activation, fail-closed interpretation | policy data (roles, constraints) in the repository | policy review and signing pipeline; separation of policy authors and activators |
| Approvals | API-based review with eligibility checks | no reviewer UI; reviewers use the API | reviewer UI, notifications, escalation and quorum rules where required |
| Database | PostgreSQL 19 with owner/runtime separation and TLS | single instance; default durability settings on Docker Desktop | managed or replicated PostgreSQL, connection pooling, tuned storage, partitioning/archival for audit tables |
| Audit | per-owner hash chains, signed checkpoints, investigation endpoint | operator-triggered checkpoints; signing key on the host | scheduled checkpoints, external timestamping or write-once storage for checkpoints, retention policy |
| Backup | encrypted, signed, coordinated backups; restore drill; replay-safe in-place restore | on-demand only; backups and keys on the same host | scheduled backups, off-host encrypted storage, calibrated RPO/RTO, regular restore drills |
| Network | default-deny internal networks, loopback-only publication, egress-filtered agent | Docker bridge networks on a developer workstation | network policies in the orchestrator, ingress with WAF/TLS termination, mTLS between services |
| Observability | traces, metrics, logs, six dashboards, eight alerts, operator-only Grafana | unauthenticated telemetry ingestion and Jaeger UI on loopback; no alert notifications | authenticated telemetry ingestion, access control on trace and log queries, notification routing and on-call |
| Agent | single local model behind a deterministic controller | one model on the host, Ollama API reachable on its port | mediated inference endpoint exposing only chat/generation, model provenance controls, larger evaluation sets |
| Performance | measured profile on one host | one user, small samples | load testing, capacity planning, SLOs |
| Supply chain | digest-pinned images, central package version pinning | images built locally | signed images, SBOMs, vulnerability scanning, reproducible builds |

See [limitations-and-open-decisions.md](limitations-and-open-decisions.md) for the open items that need an
owner decision.

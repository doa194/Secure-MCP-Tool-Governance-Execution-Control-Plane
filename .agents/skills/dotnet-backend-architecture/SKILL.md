---
name: dotnet-backend-architecture
description: >-
  Implement .NET 10 ASP.NET Core modules, protocol-aware endpoints, internal HTTP contracts, commands, durable workers, typed outcomes and bounded resilience.
---

# .NET backend architecture

## Purpose and activation

Implement .NET 10 ASP.NET Core modules, protocol-aware endpoints, internal HTTP contracts, commands, durable workers, typed outcomes and bounded resilience. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-02-domain-system-architecture-component-contracts.md` — ADR-02.01 (System Decomposition & Deployment Topology), ADR-02.02 (Governance Control Plane vs. Execution Data Plane Responsibilities)
- `ADR-02-domain-system-architecture-communication-context-reliability.md` — ADR-02.03 (Component Communication, Internal APIs & Contract Versioning), ADR-02.04 (Request Identity, Correlation, Context Propagation & Ownership), ADR-02.05 (Failure Domains, Dependency Behavior & Consistency Guarantees)
- `ADR-03-domain-backend-architecture-application-structure-processing-reliability.md` — ADR-03.01 (Application Structure: Modular Monolith, Independently Deployed Services or Hybrid), ADR-03.02 (Gateway Request-Processing Pipeline, ASP.NET Core Middleware & Endpoint Architecture), ADR-03.03 (Application Modules, Domain Boundaries, Service Interfaces & Dependency Rules), ADR-03.04 (Commands, Execution Orchestration, Background Workers & Asynchronous Processing), ADR-03.05 (Error Handling, Validation, Concurrency, Cancellation & Configuration Conventions)
- `ADR-10-domain-database-state-persistence-complete.md` — ADR-10.03 (Transaction Boundaries, Durable State Transitions & Concurrency Consistency)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Locate the owning host: lightweight Gateway, Governance modular monolith or security-oriented Broker. Keep separate composition roots; use feature-oriented modules and selective dependency inversion rather than uniform project templates.
2. Define application-facing operations and explicit typed DTOs. Use authenticated versioned HTTP/JSON for custom inter-service contracts and SDK-integrated MCP endpoints. Separate protocol parsing from business validation; use Minimal APIs for custom endpoints.
3. Keep security, invocation/lifecycle and diagnostic identifiers separate. Validate trusted context at receiving boundaries; reject unknown mandatory fields/outcomes safely. Never accept caller-supplied authority by mapping it into a trusted type.
4. Implement commands for governed operations and queries for retrieval; use selective CQRS, explicit handlers and deterministic coordination. Keep state mutations behind owner contracts and avoid unnecessary network calls between co-located modules.
5. For time-spanning work, persist responsibility before acknowledging acceptance; use owning application hosted workers, bounded claims and recovery. Do not rely on an in-memory queue as sole authority or durable work store.
6. Use typed expected outcomes, safe exception mapping, operation-specific timeouts and concurrency limits. Separate client disconnection from cancellation of durable work; never blindly retry uncertain protected effects.
7. Validate configuration at startup and separate liveness, operational readiness and security readiness. Integrate audit and diagnostics without conflating them.

## Verification and completion criteria

- Unit-test validation, outcomes and state transitions; component-test authenticated endpoints and contract mapping.
- Integration-test actual database-backed work claim and recovery where relevant.
- Verify unauthorized calls and missing dependencies do not dispatch; confirm graceful shutdown preserves durable responsibility.
- Check dependency directions and packaged artifacts do not expose Broker-only implementations to Gateway or Agent.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Generic repository/mediator abstractions without need; competing MCP parser; shared mutable domain entities over HTTP; private cross-owner database writes; blanket retries; unbounded Task.Run or fire-and-forget execution.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `adr-guided-implementation`
- `transactional-state-reliability`
- `mcp-protocol-engineering`
- `risk-based-testing`

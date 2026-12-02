---
name: governed-agent-engineering
description: >-
  Implement the bounded Microsoft Agent Framework demonstration agent, native Ollama Gemma 4 E4B adapter, dynamic MCP catalog, deterministic control, memory and behavioral evaluation.
---

# Governed AI agent engineering

## Purpose and activation

Implement the bounded Microsoft Agent Framework demonstration agent, native Ollama Gemma 4 E4B adapter, dynamic MCP catalog, deterministic control, memory and behavioral evaluation. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-05-domain-ai-agent-local-inference-complete.md` — ADR-05.01 (Demonstration Agent Topology, Responsibilities & Autonomy Boundaries), ADR-05.02 (Ollama Integration, Model Selection, Function Calling & Inference Configuration), ADR-05.03 (Tool Selection, MCP Interoperability & Execution-Request Contracts), ADR-05.04 (Agent Memory, Session State, Contextual Data & Persistence Boundaries), ADR-05.05 (Planning, Reasoning, Deterministic Workflows & Human-Interaction Design), ADR-05.06 (Agent-Side Guardrails, Untrusted Content Handling & Behavioral Security Evaluation)
- `ADR-04-domain-mcp-protocol-integration-complete.md` — ADR-04.07 (Tasks Extension, Asynchronous Tool Operations & Lifecycle Management), ADR-04.08 (Multi-Round-Trip Requests, Sampling, Elicitation & Client-Originated Interactions)
- `ADR-06-domain-identity-authentication-delegation-complete.md` — ADR-06.03 (Delegated Authorization, Token Exchange & Credential Propagation)
- `ADR-11-domain-docker-deployment-network-security-complete.md` — ADR-11.04 (Ollama Host Connectivity, Local Dependency Management & Resource Allocation)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Qualify Microsoft Agent Framework, application-owned native Ollama adapter and IChatClient integration. Verify installed Gemma 4 E4B model/tag, structured function calling and configured host connectivity; do not silently switch models or use hosted fallback.
2. Keep a single demonstration agent with a co-located deterministic controller. Separate conversational inference (no MCP needed) from governed tool operations; only expose eligible Gateway-discovered tools through deterministic function mapping.
3. Build authenticated invocation context outside model input. Bound inference time, tool iterations, argument sizes and concurrency according to accepted limits; validate model proposals before invoking the controlled MCP adapter.
4. Preserve typed tool outcomes, explicit pending lifecycle references, user clarification, separate reviewer approval and authorized status/cancellation. Do not automatically retry denied or uncertain mutations or fabricate completion.
5. Scope bounded session memory to authenticated context; selectively persist lifecycle references only as allowed by 05.04. Reauthorize lifecycle access; historical conversation or tool output never grants authority.
6. Treat model output, tool descriptions/results and user-supplied role claims as untrusted. Filter sensitive material before inference and user disclosure. Do not expose arbitrary network, shell, database or Vault capabilities.
7. Keep development-agent skills out of runtime image and prompts; independently evaluate agent behavior and enforce all backend controls without requiring compliant model behavior.

## Verification and completion criteria

- Deterministic controller tests for tool selection, malformed proposals, bounded loops and outcome handling.
- Real Ollama qualification for native structured function calling; record model identity/configuration and separate inference latency.
- Test cross-session/context isolation and pending operation access; verify model-supplied authority cannot cause forbidden effects.
- Run bounded behavioral evaluations separately from deterministic platform security acceptance.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Multi-agent expansion; cloud inference; raw credentials in model context; direct upstream MCP; unbounded autonomous loops; automatic retries of mutations; model-based security decisions.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `mcp-protocol-engineering`
- `identity-delegation-engineering`
- `adversarial-security-validation`
- `docker-network-security`

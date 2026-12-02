---
name: mcp-protocol-engineering
description: >-
  Implement or qualify official MCP C# SDK 2.x Gateway and Broker integrations, discovery, invocation, resources, stateless Streamable HTTP, Tasks and MRTR.
---

# MCP protocol engineering

## Purpose and activation

Implement or qualify official MCP C# SDK 2.x Gateway and Broker integrations, discovery, invocation, resources, stateless Streamable HTTP, Tasks and MRTR. Use this skill only for relevant development-agent tasks in Secure MCP Tool Governance & Execution Control Plane. It is a procedure, not a new architectural decision or permission grant.

## Authoritative inputs

Read root `AGENTS.md`, applicable scoped instructions and `INITIAL_PROMPT.md`. Locate `Secure-MCP-Tool-Governance-High-Level-ADR-v2.md` (ADR-000) and the files below by exact basename, normally under `docs/adr/`; discover their actual repository paths if different. Read the full relevant accepted sections, normative boundaries, validation tables and qualification registers, not only summaries. Resolve historical status via current completion indexes. All INV-01–INV-14 remain binding. If a skill differs from an accepted ADR or AGENTS.md, preserve those requirements and report the conflict; do not silently resolve it.

- `ADR-04-domain-mcp-protocol-integration-complete.md` — ADR-04.01 (MCP Gateway Model: Transparent Proxy, Virtual MCP Server or Hybrid), ADR-04.02 (Protocol Lifecycle, Version Negotiation & Capability Filtering), ADR-04.03 (Tool Registration, Discovery, Metadata, Schema Validation & Tool Design), ADR-04.04 (Resource Exposure, Context Modeling, Prompts & Supported Capability Boundaries), ADR-04.05 (Tool Invocation Routing, Argument Inspection, Result Validation & Response Handling), ADR-04.06 (Transports, Sessions, Stateless/Stateful Behavior & Connection Management), ADR-04.07 (Tasks Extension, Asynchronous Tool Operations & Lifecycle Management), ADR-04.08 (Multi-Round-Trip Requests, Sampling, Elicitation & Client-Originated Interactions)
- `ADR-13-domain-testing-security-validation-engineering-evidence-complete.md` — ADR-13.03 (MCP Protocol Conformance, Interoperability & Contract Validation)

## Before starting

Inspect the existing implementation and tests. Identify the affected component, owner, trust boundary, relevant requirement/validation IDs and dependencies. Verify actual package APIs and effective environment when needed. Keep project scope fully local, with host-native Ollama as the only planned host-native runtime service. Use only approved repository tooling and controlled fixtures; no new dependency or architectural deviation without required justification and owner approval.

## Engineering procedure

1. Qualify exact SDK and specification/extension versions using official documentation and actual package APIs. Primary revision 2026-07-28; conditional 2025-11-25 compatibility only under ADR-04.02. Record capability profiles independently for Gateway and Broker; do not advertise unqualified features.
2. Implement Gateway as an independent virtual MCP server with SDK-native lifecycle and stateless Streamable HTTP. Do not proxy arbitrary upstream methods or introduce runtime stdio/legacy SSE fallback. Authenticate and authorize applicable operations per request.
3. Resolve tools via authoritative curated registry and approved mappings. Treat upstream metadata as candidate untrusted content. List only eligible definitions; reauthorize invocation and resource reads. Expose only bounded platform-owned read-only resources under 04.04.
4. Validate bounded arguments and semantics, resolve trusted targets, bind immutable intent and map outcome/result disclosure through the common governance path. Broker independently originates protected upstream calls; use selective adapters without bypassing mandatory enforcement.
5. Implement selected modern Tasks using durable lifecycle state and authorized status/result/cancellation operations. Preserve ordinary compatibility paths as specified; a task ID is not a credential. Do not confuse transport acceptance with effect completion.
6. Implement bounded non-sensitive pre-execution form-style MRTR elicitation, with capability checks, continuation binding and revalidation. Treat clarification as untrusted input, not human approval. Reject unsupported sampling, roots, URL elicitation and other excluded capabilities according to negotiated revision.
7. Map protocol failures and governed outcomes using revision-appropriate SDK behavior; verify notification semantics, payload limits and result disclosure. Keep upstream errors and credentials out of public responses.

## Verification and completion criteria

- Independent SDK client/server interoperability plus wire-level cases for both boundaries; verify supported and unsupported version combinations.
- Exercise lifecycle, capability filtering, pagination where applicable, invalid arguments, unauthorized resource reads, Tasks ownership and MRTR continuation misuse.
- Verify forbidden optional features are omitted/rejected appropriately; confirm no upstream dispatch on denied calls.
- Record exact SDK/specification versions and qualification blockers rather than faking support.

Use the cheapest reliable test layer; run affected tests and required operational checks. Record actual commands, outcomes and relevant requirement/validation references. A mandatory failed, missing or blocked check is not a pass. Fix implementation defects without weakening controls. Never claim runtime qualification from static inspection alone.

## Avoid

- Transparent arbitrary proxy; custom JSON-RPC parser replacing SDK; protocol IDs as global invocation IDs; discovery as authority; arbitrary caller-selected endpoints; legacy feature fallback that weakens governance.

## Related skills

Load only those relevant to the current task; resolve their actual discovery paths from the repository:

- `authorization-policy-engineering`
- `secure-execution-engineering`
- `governed-agent-engineering`
- `risk-based-testing`

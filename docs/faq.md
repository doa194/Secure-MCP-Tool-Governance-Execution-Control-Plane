# Frequently asked questions

> **In plain words:** short answers to the questions people usually ask when they first meet this
> platform, with links to the detailed pages.

## About the idea

**What problem does this solve?**
AI agents can call tools that change real systems. If the agent is tricked (for example by a prompt
injection) or simply wrong, it can do damage. This platform sits between AI clients and those tools and
makes sure that every call is made by a known person, allowed by policy, approved by a human when risky,
executed exactly once by a separate component with short-lived credentials, and recorded in tamper-evident
evidence. See [concepts-explained.md](concepts-explained.md).

**Is the AI model trusted?**
No. The model can only *propose* calls. Its words never count as identity, permission or approval. In the
recorded runs the model did propose a production restart after a prompt injection — 3 times out of 3 — and
the platform denied it every time ([demonstration-agent.md](demonstration-agent.md)).

**Why not just give the agent a restricted API key?**
A key cannot express "only staging, only up to medium risk, only for 15 minutes, only on behalf of alice,
and a human must approve critical targets", and it cannot tell you afterwards who asked for what. The
reasons for each design choice are in [design-decisions.md](design-decisions.md).

**Does it work with any MCP client?**
Any client that speaks MCP revision 2026-07-28 or 2025-11-25 over Streamable HTTP and can do OAuth with
Keycloak. Tasks and form clarification are used when the client declares them
([mcp-protocol-profile.md](mcp-protocol-profile.md)).

## About safety

**What happens if a component is down?**
Nothing unsafe: the platform fails closed. If OPA is down, nothing is decided; if Vault is sealed, no
credentials are issued; if the Broker is down, authorities expire and are never executed later. Each case
is a recorded scenario (FT-03, FT-04, FT-05 in [scenario-catalogue.md](scenario-catalogue.md)).

**What if the answer from a target is lost — will it be done twice?**
No. The operation becomes `uncertain`, is never retried automatically, and an operator reconciles it from the
target's own receipt (FT-01). A client can also use a submission key so that repeating a call returns the
same operation (EX-01).

**Can someone approve their own request?**
No. The policy's review rule excludes the requester, roles are read fresh from Keycloak, and an approval is
bound to the exact request's digest. Writing "approved" in chat does nothing
([approvals-and-execution-authority.md](approvals-and-execution-authority.md)).

**Can an approval or permission be used twice?**
No. A decision is final (a second decision returns 409), and an execution authority is consumed exactly
once even under concurrency (integration test `Concurrent_consumption_admits_exactly_one_execution`,
scenario AP-03).

**What happens to old approvals when a backup is restored?**
They are disarmed. A restore enters recovery mode, invalidates restored approvals and authorities, marks
unfinished work `uncertain`, and waits for an operator ([backup-and-recovery.md](backup-and-recovery.md),
scenario RC-01).

**Could the agent bypass the Gateway and call the tools directly?**
Not over the network: the agent's container can reach only the Gateway, Keycloak and host Ollama; 16 other
destinations, including the protected servers, Vault and the databases, are blocked (NET-01). A person with
administrator access to the host can bypass anything; that is a stated assumption
([security-model.md](security-model.md)).

**Are secrets ever written to logs?**
The CR-01 scenario searches container logs, traces, both audit chains, Vault's audit log and evidence
packages for 31 known secret values and anything that looks like a bearer token; it found none
([verification-evidence.md](verification-evidence.md#8-containment-hardening-and-secrets)).

**How do I know the audit log was not changed?**
Run `python scripts/manage.py audit-verify`. An independent Python implementation recomputes every hash and
checks the operator's signed checkpoints, which also detects a complete, consistent rewrite or a rollback
([audit-and-evidence.md](audit-and-evidence.md)).

## About running it

**What do I need?**
Docker Desktop with about 8 GB of memory, Python 3.13+, and Ollama with `gemma4:e4b` (checked by
`preflight`). The .NET SDK is needed only to run the .NET tests ([setup-guide.md](setup-guide.md)).

**How long does setup take?**
About 4 minutes for `bootstrap` with prebuilt images (222 s measured); the first image build adds several
minutes.

**Do I need Ollama if I don't use the agent?**
At runtime no, but `bootstrap` runs `preflight`, which requires it
([limitations-and-open-decisions.md](limitations-and-open-decisions.md)).

**How do I try it by hand?**
Follow the [getting-started tutorial](getting-started-tutorial.md): sign in as test users, call tools, get
refused, approve a risky change and investigate it.

**How fast is it?**
About 0.4 s median for a governed read at concurrency 1 and about 4 governed reads per second at concurrency 4
on the reference laptop; listing tools takes about 20–30 ms ([performance.md](performance.md)).

**After restarting my computer nothing works. Why?**
Vault comes back sealed on purpose. Run `python scripts/manage.py up`
([troubleshooting.md](troubleshooting.md)).

**How do I remove everything?**
`python scripts/manage.py reset --confirm secure-mcp-governance` deletes all platform state; the setup guide
lists how to remove images and generated files too ([setup-guide.md](setup-guide.md#9-clean-up-completely)).

## About proof and testing

**How do I know it really works?**
[verification-evidence.md](verification-evidence.md) shows recorded output of the running platform for every
major claim, and every item can be reproduced with the listed commands.

**How many tests are there?**
18 policy tests, 58 .NET unit tests, 20 .NET integration tests against a real PostgreSQL, 13 Python tooling
tests and 47 live scenarios; all pass ([testing-strategy.md](testing-strategy.md),
[test-reference.md](test-reference.md)).

**Is it production-ready?**
The security design is; the operations around it are simplified for one machine (no high availability, all
Vault key shares in one file, synthetic users, no alert delivery). See
[production-considerations.md](production-considerations.md).

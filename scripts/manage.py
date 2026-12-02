#!/usr/bin/env python3
"""Trusted host-side lifecycle tool for the Secure MCP Governance platform.

Why this file exists: every operator action (provisioning, bootstrap, policy activation, enrollment,
verification, backup/restore, audit checkpoints, shutdown) goes through one reviewed entry point that
only ever touches THIS Compose project (explicit project name and directory). Destructive commands
require an explicit confirmation argument.

Usage:  python scripts/manage.py <command> [options]      (run `python scripts/manage.py -h` for the list)
"""
from __future__ import annotations

import argparse
import json
import socket
import sys
import time
import urllib.request

sys.path.insert(0, str(__import__("pathlib").Path(__file__).resolve().parent))

from secmcp_ops import paths, policy, provisioning, vault  # noqa: E402
from secmcp_ops.http import Client  # noqa: E402
from secmcp_ops.shell import CommandError, compose, info, run  # noqa: E402

CORE_INFRA = ["postgres", "inventory-db", "keycloak", "vault", "opa", "jaeger", "prometheus", "loki", "grafana"]
APPLICATIONS = ["operations-mcp", "inventory-mcp", "broker", "governance", "gateway"]
PUBLISHED_PORTS = {7443: "gateway", 8443: "keycloak", 9443: "governance management", 3000: "grafana", 16686: "jaeger ui"}
EXPECTED_MODEL = "gemma4:e4b"


# ---------------------------------------------------------------------------------------------- checks
def cmd_preflight(_args=None) -> bool:
    """Checks Docker, Compose, Python packages, host Ollama + model and free loopback ports."""
    ok = True

    def check(name: str, passed: bool, detail: str = "") -> None:
        nonlocal ok
        ok &= passed
        print(f"  [{'ok' if passed else 'FAIL'}] {name}{(' - ' + detail) if detail else ''}")

    docker = run(["docker", "version", "--format", "{{.Server.Version}}"], check=False)
    check("docker engine reachable", docker.returncode == 0, docker.stdout.strip())
    comp = run(["docker", "compose", "version", "--short"], check=False)
    check("docker compose v2+", comp.returncode == 0, comp.stdout.strip())
    try:
        import cryptography  # noqa: F401
        check("python cryptography package", True)
    except ImportError:
        check("python cryptography package", False, "pip install -r scripts/requirements.txt")
    try:
        with urllib.request.urlopen("http://127.0.0.1:11434/api/tags", timeout=5) as resp:
            models = {m["name"]: m.get("digest", "") for m in json.load(resp).get("models", [])}
        check("host Ollama reachable on loopback", True)
        check(f"model {EXPECTED_MODEL} present (not pulled by this tool)", EXPECTED_MODEL in models,
              models.get(EXPECTED_MODEL, "missing")[:12])
    except OSError as exc:
        check("host Ollama reachable on loopback", False, str(exc))
    running = set(_project_containers())
    for port, name in PUBLISHED_PORTS.items():
        with socket.socket() as s:
            in_use = s.connect_ex(("127.0.0.1", port)) == 0
        check(f"port 127.0.0.1:{port} ({name}) free or owned by this project", not in_use or bool(running), "in use" if in_use else "")
    return ok


def _project_containers() -> list[str]:
    result = compose("ps", "-a", "--format", "{{.Service}}", check=False)
    return [line for line in result.stdout.splitlines() if line.strip()]


def _service_states() -> dict:
    result = compose("ps", "-a", "--format", "json", check=False)
    states = {}
    for line in result.stdout.splitlines():
        line = line.strip()
        if not line:
            continue
        items = json.loads(line)
        for item in items if isinstance(items, list) else [items]:
            states[item["Service"]] = {"state": item.get("State"), "health": item.get("Health"), "status": item.get("Status")}
    return states


def wait_healthy(services: list[str], timeout: int = 300) -> None:
    deadline = time.time() + timeout
    pending = list(services)
    while pending and time.time() < deadline:
        states = _service_states()
        pending = [s for s in services if not (states.get(s, {}).get("state") == "running"
                                               and states.get(s, {}).get("health") in ("healthy", "", None))]
        if pending:
            time.sleep(3)
    if pending:
        raise CommandError(f"services not healthy in time: {', '.join(pending)}")


def wait_http(url: str, timeout: int = 180) -> None:
    client = Client()
    deadline = time.time() + timeout
    last = None
    while time.time() < deadline:
        try:
            last = client.get(url, timeout=5).status
            if last == 200:
                return
        except OSError as exc:
            last = str(exc)
        time.sleep(3)
    raise CommandError(f"{url} not ready ({last})")


# ------------------------------------------------------------------------------------------- lifecycle
def cmd_init(args=None) -> None:
    """Generates secrets, local CA/certificates, rendered realm, OPA token hashes, interlock, signing key."""
    provisioning.init_all(rotate_certificates=bool(getattr(args, "rotate_certificates", False)))


def cmd_build(_args=None) -> None:
    """Builds all project container images (pinned base images)."""
    info("building images (first build downloads pinned base images and NuGet packages)")
    compose("--profile", "agent", "--profile", "ops", "build", capture=False, timeout=3600)


def cmd_vault_init(_args=None) -> None:
    """Initializes Vault (3 key shares, threshold 2; custody file in deploy/.operator) and unseals it."""
    vault.init()
    vault.unseal()


def cmd_vault_unseal(_args=None) -> None:
    """Unseals Vault after a restart using the operator-held key shares."""
    vault.unseal()


def cmd_vault_configure(_args=None) -> None:
    """Applies least-privilege Vault configuration (audit, secrets engines, JWT roles, policies)."""
    vault.configure()


def cmd_migrate(_args=None) -> None:
    """Runs the Governance and Broker owner-scoped database migrations (one-shot containers)."""
    for job in ("governance-migrate", "broker-migrate"):
        info(f"running {job}")
        compose("run", "--rm", "--no-deps", job, profiles=["ops"], capture=False)


def cmd_up(args=None) -> None:
    """Starts the platform in dependency order. Vault is unsealed if custody material exists."""
    policy.ensure_initial_bundle()
    compose("up", "-d", *CORE_INFRA, capture=False)
    wait_healthy(["postgres", "inventory-db", "keycloak", "vault"])
    if vault.INIT_FILE.exists():
        vault.unseal()
    compose("up", "-d", *APPLICATIONS, capture=False)
    wait_http(paths.GOVERNANCE_API + "/health/live")
    wait_http("https://localhost:7443/health/live")
    info("platform started; run `manage.py status` for readiness")


def cmd_policy_test(_args=None) -> None:
    """Runs the OPA policy unit tests in the pinned OPA image."""
    print(policy.test())


def cmd_policy_build(_args=None) -> None:
    """Builds the immutable policy bundle (revision derived from the source digest)."""
    revision, digest, artifact = policy.build()
    print(json.dumps({"revision": revision, "artifactDigest": digest, "artifact": str(artifact)}, indent=2))


def cmd_policy_activate(args) -> None:
    from secmcp_ops.governance import ManagementApi
    print(json.dumps(policy.activate(ManagementApi("erin"), reason=args.reason), indent=2))


def cmd_enroll(_args=None) -> None:
    """Provision candidate tools from the reviewed registry document, let the Broker observe the
    upstream definitions, then approve trust and enable each observed candidate (governance-admin)."""
    from secmcp_ops.governance import ManagementApi
    admin = ManagementApi("dave")
    print(json.dumps(admin.post("/api/v1/admin/registry/provision"), indent=2))
    for server in ("operations-mcp", "inventory-mcp"):
        report = admin.post(f"/api/v1/admin/registry/servers/{server}/reconcile")
        print(json.dumps(report, indent=2))
    for tool in admin.get("/api/v1/admin/registry"):
        for rev in tool["revisions"]:
            if rev["trustState"] == "candidate" and rev["upstreamObserved"]:
                admin.post(f"/api/v1/admin/registry/tools/{tool['toolId']}/trust/approve",
                           {"revision": rev["revision"], "reason": "reviewed registry enrollment"})
        if not tool["enabled"]:
            admin.post(f"/api/v1/admin/registry/tools/{tool['toolId']}/enable", {"reason": "reviewed registry enrollment"})
    for tool in admin.get("/api/v1/admin/registry"):
        states = ",".join(f"r{r['revision']}:{r['trustState']}" for r in tool["revisions"])
        print(f"  {tool['exposedName']:<34} enabled={tool['enabled']!s:<5} {states}")


def cmd_bootstrap(args) -> None:
    """One-shot first start: provision, build, start, initialize Vault, migrate, activate, enroll."""
    if not cmd_preflight():
        raise CommandError("preflight failed")
    cmd_init()
    if not args.skip_build:
        cmd_build()
    policy.ensure_initial_bundle()
    compose("up", "-d", *CORE_INFRA, capture=False)
    wait_healthy(["postgres", "inventory-db", "keycloak", "vault"])
    # Keycloak's realm import does not apply references to its built-in "kc-admin-api" scope (observed
    # with 26.8); without them current-identity checks fail closed. Reconcile before anything uses them.
    from secmcp_ops import keycloak_admin
    keycloak_admin.sync_client_scopes()
    vault.init()
    vault.unseal()
    vault.configure()
    cmd_migrate()
    compose("up", "-d", *APPLICATIONS, capture=False)
    wait_http(paths.GOVERNANCE_API + "/health/live")
    wait_http("https://localhost:7443/health/live")
    from secmcp_ops.governance import ManagementApi
    policy.activate(ManagementApi("erin"), reason="initial activation")
    cmd_enroll()
    info("bootstrap complete")


def cmd_status(_args=None) -> None:
    """Shows container states, Vault seal state, health endpoints and the recovery interlock."""
    states = _service_states()
    for name in sorted(states):
        s = states[name]
        print(f"  {name:<18} {s['state']:<10} {s['health'] or '-':<10} {s['status']}")
    try:
        vs = vault.status()
        print(f"  vault: initialized={vs.get('initialized')} sealed={vs.get('sealed')}")
    except CommandError as exc:
        print(f"  vault: {exc}")
    client = Client()
    for name, url in (("governance", paths.GOVERNANCE_API), ("gateway", "https://localhost:7443")):
        for probe in ("live", "ready", "security"):
            try:
                resp = client.get(f"{url}/health/{probe}", timeout=5)
                print(f"  {name}/health/{probe}: {resp.status} {resp.text[:160]}")
            except OSError as exc:
                print(f"  {name}/health/{probe}: unreachable ({exc})")
    print(f"  interlock: {provisioning.read_interlock() if paths.INTERLOCK.exists() else 'missing'}")


def cmd_agent_chat(args) -> None:
    """Starts an interactive session with the demonstration agent (device sign-in in your browser)."""
    extra = ["--delegation", args.delegation] if args.delegation else []
    compose("--profile", "agent", "run", "--rm", "agent", "chat", *extra, capture=False, timeout=24 * 3600)


def cmd_logs(args) -> None:
    """Shows recent logs of one service of this project."""
    compose("--profile", "agent", "--profile", "ops", "logs", "--tail", str(args.tail), args.service, capture=False)


def cmd_stop(_args=None) -> None:
    """Stops all project containers (state is kept)."""
    compose("--profile", "agent", "stop", capture=False)


def cmd_down(_args=None) -> None:
    """Removes this project's containers and networks; named volumes (state) are kept."""
    compose("--profile", "agent", "--profile", "ops", "down", "--remove-orphans", capture=False)


def cmd_reset(args) -> None:
    """Deletes this project's containers, networks AND volumes (all platform state). Requires
    --confirm secure-mcp-governance. Generated secrets, certificates, keys and backups are kept; the Vault
    custody file, active policy bundle and signed checkpoints of the deleted state are retired (moved)."""
    if args.confirm != paths.PROJECT:
        raise CommandError(f"refusing: pass --confirm {paths.PROJECT} to delete all state of this project")
    compose("--profile", "agent", "--profile", "ops", "down", "--volumes", "--remove-orphans", capture=False)
    # Material that belonged to the deleted state is retired (moved aside), never deleted.
    stamp = time.strftime("%Y%m%dT%H%M%S")
    if vault.INIT_FILE.exists():
        archived = vault.INIT_FILE.with_name(f"vault-init.{stamp}.retired.json")
        vault.INIT_FILE.rename(archived)
        info(f"previous vault custody file kept as {archived.name}")
    if policy.ACTIVE_BUNDLE.exists():
        retired_dir = paths.RUNTIME / "opa" / "retired"
        retired_dir.mkdir(parents=True, exist_ok=True)
        policy.ACTIVE_BUNDLE.rename(retired_dir / f"securemcp-{stamp}.tar.gz")
    from secmcp_ops import checkpoints
    signed = sorted(checkpoints.CHECKPOINT_DIR.glob("*.json")) if checkpoints.CHECKPOINT_DIR.exists() else []
    if signed:
        # Checkpoints signed the deleted audit chains; the new deployment starts a new lineage.
        retired_dir = checkpoints.CHECKPOINT_DIR / "retired" / f"reset-{stamp}"
        retired_dir.mkdir(parents=True, exist_ok=True)
        for f in signed:
            f.rename(retired_dir / f.name)
        info(f"{len(signed)} signed checkpoint(s) retired to {retired_dir.relative_to(paths.ROOT)}")


def main() -> int:
    parser = argparse.ArgumentParser(prog="manage.py", description=__doc__.splitlines()[0])
    sub = parser.add_subparsers(dest="command", required=True)
    simple = {
        "preflight": cmd_preflight, "build": cmd_build, "up": cmd_up, "status": cmd_status,
        "stop": cmd_stop, "down": cmd_down, "migrate": cmd_migrate, "vault-init": cmd_vault_init,
        "vault-unseal": cmd_vault_unseal, "vault-configure": cmd_vault_configure, "policy-test": cmd_policy_test,
        "policy-build": cmd_policy_build, "enroll": cmd_enroll,
    }
    for name, fn in simple.items():
        sub.add_parser(name, help=(fn.__doc__ or "").strip().splitlines()[0] if fn.__doc__ else None).set_defaults(fn=fn)
    p = sub.add_parser("init", help=(cmd_init.__doc__ or "").strip())
    p.add_argument("--rotate-certificates", action="store_true",
                   help="reissue the local CA and all service certificates (restart services and run vault-configure afterwards)")
    p.set_defaults(fn=cmd_init)
    p = sub.add_parser("bootstrap", help="first start: init, build, start, vault, migrate, policy, enroll")
    p.add_argument("--skip-build", action="store_true")
    p.set_defaults(fn=cmd_bootstrap)
    p = sub.add_parser("policy-activate", help="controlled policy activation (platform-operator)")
    p.add_argument("--reason", default="policy activation")
    p.set_defaults(fn=cmd_policy_activate)
    p = sub.add_parser("agent-chat", help=(cmd_agent_chat.__doc__ or "").strip())
    p.add_argument("--delegation", help="delegation grant id created by the signed-in user")
    p.set_defaults(fn=cmd_agent_chat)
    p = sub.add_parser("logs", help=(cmd_logs.__doc__ or "").strip())
    p.add_argument("service")
    p.add_argument("--tail", type=int, default=200)
    p.set_defaults(fn=cmd_logs)
    p = sub.add_parser("reset", help="DELETE all state of this project (requires --confirm)")
    p.add_argument("--confirm", default="")
    p.set_defaults(fn=cmd_reset)

    from secmcp_ops import cli_extensions
    cli_extensions.register(sub)

    args = parser.parse_args()
    try:
        result = args.fn(args)
        return 0 if result is not False else 1
    except CommandError as exc:
        print(f"error: {exc}", file=sys.stderr)
        return 1


if __name__ == "__main__":
    sys.exit(main())

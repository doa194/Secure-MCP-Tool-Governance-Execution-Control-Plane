"""Keycloak realm reconciliation for operator tooling.

Why this file exists: Keycloak imports the rendered realm only when the realm does not exist yet. When
the reviewed realm template later changes client scope assignments, this helper applies those
assignments (and any client scope added to the template since) to the running realm through the admin
REST API, using the bootstrap administrator credential held by the operator
(deploy/secrets/keycloak_admin_password). It creates missing client scopes and ADDS or REMOVES client-scope
links of clients defined in the template; it never touches users or credentials.
"""
from __future__ import annotations

import json
import time

from . import paths, provisioning
from .http import Client
from .shell import CommandError, info


def _admin_token(http: Client, wait_seconds: int = 120) -> str:
    # Right after the first start Keycloak can report healthy while realm import still answers 503,
    # so transient 5xx / connection errors are retried for a bounded time.
    deadline = time.time() + wait_seconds
    last = None
    while True:
        try:
            resp = http.post(f"{paths.KEYCLOAK_PUBLIC}/realms/master/protocol/openid-connect/token",
                             data={"grant_type": "password", "client_id": "admin-cli", "username": "bootstrap-admin",
                                   "password": provisioning.secret("keycloak_admin_password")})
            if resp.status == 200:
                return resp.json()["access_token"]
            last = resp.status
            if resp.status < 500:
                break  # wrong credentials or client: retrying will not help
        except OSError as exc:
            last = type(exc).__name__
        if time.time() > deadline:
            break
        time.sleep(3)
    raise CommandError(f"keycloak admin sign-in failed ({last})")


def sync_client_scopes() -> list[str]:
    template = json.loads((paths.RUNTIME / "keycloak" / "secure-mcp-realm.json").read_text(encoding="utf-8"))
    http = Client()
    headers = {"Authorization": f"Bearer {_admin_token(http)}"}
    base = f"{paths.KEYCLOAK_PUBLIC}/admin/realms/{paths.REALM}"
    scopes = {s["name"]: s["id"] for s in http.get(f"{base}/client-scopes", headers=headers).json()}
    changes = []
    for scope in template.get("clientScopes", []):
        if scope["name"] not in scopes:
            # New reviewed scope (with its mappers) added to the template after the first import.
            created = http.post(f"{base}/client-scopes", json_body=scope, headers=headers)
            if created.status not in (201, 409):
                raise CommandError(f"could not create client scope {scope['name']} ({created.status})")
            changes.append(f"+client scope {scope['name']}")
    scopes = {s["name"]: s["id"] for s in http.get(f"{base}/client-scopes", headers=headers).json()}
    for client in template["clients"]:
        found = http.get(f"{base}/clients?clientId={client['clientId']}", headers=headers).json()
        if not found:
            continue
        cid = found[0]["id"]
        for kind, key in (("default", "defaultClientScopes"), ("optional", "optionalClientScopes")):
            desired = set(client.get(key, []))
            current = {s["name"] for s in http.get(f"{base}/clients/{cid}/{kind}-client-scopes", headers=headers).json()}
            for name in sorted(desired - current):
                http.request("PUT", f"{base}/clients/{cid}/{kind}-client-scopes/{scopes[name]}", headers=headers)
                changes.append(f"{client['clientId']}: +{kind} {name}")
            for name in sorted(current - desired):
                http.request("DELETE", f"{base}/clients/{cid}/{kind}-client-scopes/{scopes[name]}", headers=headers)
                changes.append(f"{client['clientId']}: -{kind} {name}")
    info(f"keycloak client scopes reconciled ({len(changes)} change(s))")
    return changes

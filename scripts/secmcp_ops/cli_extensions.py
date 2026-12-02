"""Registers the evidence-oriented commands (audit checkpoints, scenarios, reconciliation, backup/restore,
measurements) on the manage.py command line. Kept separate so the core lifecycle commands stay small."""
from __future__ import annotations

import json


def register(sub) -> None:
    from . import backup, checkpoints, observability, perf, scenarios
    checkpoints.register(sub)
    scenarios.register(sub)
    backup.register(sub)
    perf.register(sub)
    sub.add_parser("observability-generate", help="regenerate Grafana dashboards and alert rules from the reviewed spec").set_defaults(
        fn=lambda _a: print("\n".join(observability.generate())))
    sub.add_parser("observability-validate", help="evaluate every dashboard/alert query against the live Prometheus").set_defaults(
        fn=lambda _a: print(json.dumps(observability.validate(), indent=2)))

    p = sub.add_parser("reconcile", help="establish an uncertain operation's outcome from the target receipt (platform-operator)")
    p.add_argument("invocation_id")
    p.set_defaults(fn=_reconcile)

    p = sub.add_parser("keycloak-sync", help="apply client-scope assignments from the realm template to the running realm")
    p.set_defaults(fn=_keycloak_sync)


def _reconcile(args) -> None:
    from .governance import ManagementApi
    print(json.dumps(ManagementApi("erin").post(f"/api/v1/admin/operations/{args.invocation_id}/reconcile", expect=(200,)), indent=2))


def _keycloak_sync(_args) -> None:
    from . import keycloak_admin
    for change in keycloak_admin.sync_client_scopes():
        print("  " + change)

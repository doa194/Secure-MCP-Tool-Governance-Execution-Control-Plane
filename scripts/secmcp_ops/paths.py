"""Well-known repository paths used by the operations tooling."""
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
DEPLOY = ROOT / "deploy"
SECRETS = DEPLOY / "secrets"
CERTS = DEPLOY / "certs"
OPERATOR = DEPLOY / ".operator"
RUNTIME = DEPLOY / ".runtime"
POLICY = ROOT / "policy"
POLICY_DIST = POLICY / "dist"
EVIDENCE = ROOT / "evidence" / "runs"
BACKUPS = ROOT / "backups"
INTERLOCK = OPERATOR / "interlock" / "state.json"
PROJECT = "secure-mcp-governance"

GATEWAY_URL = "https://localhost:7443/mcp"
GOVERNANCE_API = "https://localhost:9443"
KEYCLOAK_PUBLIC = "https://keycloak.localhost:8443"
REALM = "secure-mcp"
ISSUER = f"{KEYCLOAK_PUBLIC}/realms/{REALM}"

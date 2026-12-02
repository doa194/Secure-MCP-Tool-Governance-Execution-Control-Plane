"""Client for the Governance management API (published on host loopback :9443).

Each instance is bound to one signed-in TEST user and uses that user's own access token
(governance-cli public client, audience governance-api). The API itself enforces roles, so this
client cannot do more than the signed-in user is allowed to do.
"""
from __future__ import annotations

from . import identity, paths
from .http import Client
from .shell import CommandError


class ApiError(CommandError):
    def __init__(self, status: int, body: str):
        super().__init__(f"governance API returned {status}: {body[:300]}")
        self.status = status
        self.body = body


class ManagementApi:
    def __init__(self, user: str):
        self.user = user
        self.token = identity.access_token(user, client_id="governance-cli")
        self.http = Client()

    def _headers(self) -> dict:
        return {"Authorization": f"Bearer {self.token}", "Accept": "application/json"}

    def get(self, path: str, expect=(200,)):
        resp = self.http.get(paths.GOVERNANCE_API + path, headers=self._headers())
        if resp.status not in expect:
            raise ApiError(resp.status, resp.text)
        return resp.json()

    def post(self, path: str, body: dict | None = None, expect=(200, 204)):
        resp = self.http.post(paths.GOVERNANCE_API + path, json_body=body or {}, headers=self._headers())
        if resp.status not in expect:
            raise ApiError(resp.status, resp.text)
        return resp.json() if resp.body else {}

    def raw(self, method: str, path: str, body: dict | None = None):
        return self.http.request(method, paths.GOVERNANCE_API + path, json_body=body, headers=self._headers())

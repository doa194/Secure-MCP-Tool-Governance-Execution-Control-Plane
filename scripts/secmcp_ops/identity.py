"""Scripted sign-in for synthetic TEST users of the local realm (used by bootstrap, tests and scenarios).

It performs the real OIDC Authorization Code flow with PKCE (S256) against Keycloak by submitting
Keycloak's own login form, exactly like a browser would; the resource-owner password grant is not used.
It can also approve a device-authorization request (to automate the agent's device sign-in in scenarios).
Passwords come from deploy/secrets/test-users.json; tokens are returned in memory and never written to disk.
"""
from __future__ import annotations

import base64
import hashlib
import html
import re
import secrets
import urllib.parse

from . import paths, provisioning
from .http import Client

REDIRECT = "http://127.0.0.1:8765/callback"
AUTH = f"{paths.ISSUER}/protocol/openid-connect/auth"
TOKEN = f"{paths.ISSUER}/protocol/openid-connect/token"


class LoginError(RuntimeError):
    pass


def _form_action(page) -> str:
    """Returns the absolute action URL of Keycloak's login form (actions may be relative)."""
    match = re.search(r'<form[^>]*id="kc-form-login"[^>]*action="([^"]+)"', page.text) or re.search(r'<form[^>]*action="([^"]+)"', page.text)
    if not match:
        raise LoginError("login form not found")
    return urllib.parse.urljoin(page.url, html.unescape(match.group(1)))


def login(user: str, client_id: str = "mcp-test-client", password: str | None = None, scope: str = "openid") -> dict:
    """Returns the token response for a test user via Authorization Code + PKCE."""
    password = password or provisioning.test_password(user)
    verifier = secrets.token_urlsafe(48)
    challenge = base64.urlsafe_b64encode(hashlib.sha256(verifier.encode()).digest()).rstrip(b"=").decode()
    state = secrets.token_urlsafe(16)
    client = Client(follow_redirects=False)
    query = urllib.parse.urlencode({"client_id": client_id, "response_type": "code", "scope": scope, "redirect_uri": REDIRECT,
                                    "state": state, "code_challenge": challenge, "code_challenge_method": "S256"})
    page = client.get(f"{AUTH}?{query}")
    if page.status != 200:
        raise LoginError(f"authorization endpoint returned {page.status}")
    posted = client.post(_form_action(page), data={"username": user, "password": password, "credentialId": ""})
    location = posted.headers.get("Location") if posted.status in (302, 303) else None
    if not location or not location.startswith(REDIRECT):
        raise LoginError(f"login for {user} was not accepted (status {posted.status})")
    params = urllib.parse.parse_qs(urllib.parse.urlparse(location).query)
    if params.get("state", [""])[0] != state:
        raise LoginError("state mismatch")
    token = Client().post(TOKEN, data={"grant_type": "authorization_code", "client_id": client_id, "code": params["code"][0],
                                       "redirect_uri": REDIRECT, "code_verifier": verifier})
    if token.status != 200:
        raise LoginError(f"code exchange failed ({token.status})")
    return token.json()


def access_token(user: str, client_id: str = "mcp-test-client") -> str:
    return login(user, client_id)["access_token"]


def approve_device(verification_uri_complete: str, user: str) -> None:
    """Completes a pending device authorization by signing in as a test user and granting consent."""
    client = Client(follow_redirects=True)
    page = client.get(verification_uri_complete)
    if "kc-form-login" in page.text or "username" in page.text:
        page = client.post(_form_action(page), data={"username": user, "password": provisioning.test_password(user), "credentialId": ""})
    # Device flow consent screen (if shown): accept.
    consent = re.search(r'<form[^>]*action="([^"]+)"[^>]*>.*?name="accept"', page.text, re.S)
    if consent:
        page = client.post(urllib.parse.urljoin(page.url, html.unescape(consent.group(1))), data={"accept": "Yes"})
    if page.status >= 400:
        raise LoginError(f"device approval failed ({page.status})")

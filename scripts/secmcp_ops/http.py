"""Minimal HTTPS client for operator tooling and scenarios (standard library only).

Trusts ONLY the project's local CA. The canonical issuer host keycloak.localhost is not resolvable by the
Windows resolver (browsers resolve *.localhost internally), so this process maps localhost names to the
IPv4 loopback address in-process. No system hosts file or global setting is changed.
"""
from __future__ import annotations

import json
import socket
import ssl
import urllib.error
import urllib.parse
import urllib.request
from http.cookiejar import CookieJar

from . import paths

_original_getaddrinfo = socket.getaddrinfo


def _getaddrinfo(host, *args, **kwargs):
    # Published ports listen on 127.0.0.1 only. On Windows "localhost" resolves to ::1 first, which costs a
    # connection timeout per request; resolving it (and *.localhost) to IPv4 loopback avoids that.
    if isinstance(host, str) and (host == "localhost" or host.endswith(".localhost")):
        host = "127.0.0.1"
    return _original_getaddrinfo(host, *args, **kwargs)


socket.getaddrinfo = _getaddrinfo


def ssl_context() -> ssl.SSLContext:
    context = ssl.create_default_context(cafile=str(paths.CERTS / "ca" / "ca.crt"))
    context.check_hostname = True
    return context


class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self, req, fp, code, msg, headers, newurl):  # noqa: D401 - stdlib signature
        return None


class Response:
    def __init__(self, status: int, headers, body: bytes, url: str = ""):
        self.status = status
        self.headers = headers
        self.body = body
        self.url = url  # final URL after redirects; relative links in the page resolve against it

    def json(self):
        return json.loads(self.body.decode("utf-8")) if self.body else None

    @property
    def text(self) -> str:
        return self.body.decode("utf-8", errors="replace")


class Client:
    def __init__(self, follow_redirects: bool = True):
        self.cookies = CookieJar()
        handlers = [urllib.request.HTTPSHandler(context=ssl_context()), urllib.request.HTTPCookieProcessor(self.cookies)]
        if not follow_redirects:
            handlers.append(NoRedirect())
        self.opener = urllib.request.build_opener(*handlers)

    def request(self, method: str, url: str, *, data=None, json_body=None, headers: dict | None = None, timeout: float = 30) -> Response:
        body = None
        hdrs = dict(headers or {})
        if json_body is not None:
            body = json.dumps(json_body).encode("utf-8")
            hdrs.setdefault("Content-Type", "application/json")
        elif data is not None:
            body = urllib.parse.urlencode(data).encode("utf-8")
            hdrs.setdefault("Content-Type", "application/x-www-form-urlencoded")
        req = urllib.request.Request(url, data=body, method=method, headers=hdrs)
        try:
            with self.opener.open(req, timeout=timeout) as resp:
                return Response(resp.status, resp.headers, resp.read(), resp.geturl())
        except urllib.error.HTTPError as err:
            return Response(err.code, err.headers, err.read(), url)

    def get(self, url: str, **kw) -> Response:
        return self.request("GET", url, **kw)

    def post(self, url: str, **kw) -> Response:
        return self.request("POST", url, **kw)

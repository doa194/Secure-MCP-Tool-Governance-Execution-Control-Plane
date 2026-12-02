"""Subprocess helpers. Commands are always argument arrays (no shell interpolation of untrusted values)."""
from __future__ import annotations

import subprocess
import sys

from . import paths


class CommandError(RuntimeError):
    pass


def run(args: list[str], *, cwd=None, check: bool = True, capture: bool = True, input_text: str | None = None, timeout: int = 600) -> subprocess.CompletedProcess:
    result = subprocess.run(args, cwd=cwd, input=input_text, text=True, capture_output=capture, timeout=timeout,
                            encoding="utf-8", errors="replace")
    if check and result.returncode != 0:
        detail = (result.stderr or result.stdout or "").strip().splitlines()[-5:]
        raise CommandError(f"command failed ({result.returncode}): {' '.join(args[:4])} ...\n" + "\n".join(detail))
    return result


def compose(*args: str, check: bool = True, capture: bool = True, input_text: str | None = None, timeout: int = 900, profiles: list[str] | None = None):
    """Runs docker compose for THIS project only (explicit project name and directory)."""
    cmd = ["docker", "compose", "--project-directory", str(paths.DEPLOY), "-p", paths.PROJECT]
    for profile in profiles or []:
        cmd += ["--profile", profile]
    return run(cmd + list(args), cwd=paths.DEPLOY, check=check, capture=capture, input_text=input_text, timeout=timeout)


def info(message: str) -> None:
    print(f"[secmcp] {message}", file=sys.stderr, flush=True)

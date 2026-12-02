"""Trusted host-side operations tooling for the Secure MCP Governance control plane.

Runs on the operator's machine only (never inside a workload). It provisions secrets and certificates,
drives the Docker Compose lifecycle, bootstraps Vault, activates policy releases, enrolls tools, takes
backups and signs audit checkpoints. Commands are exposed through scripts/manage.py.
"""

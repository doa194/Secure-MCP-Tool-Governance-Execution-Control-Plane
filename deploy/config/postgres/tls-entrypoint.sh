#!/bin/bash
# Copies the mounted TLS key pair into a postgres-owned location with 0600 permissions (PostgreSQL refuses
# keys readable by others, and bind mounts from the host cannot carry that ownership), then hands over to
# the official image entrypoint. Runs on every start so rotated certificates are picked up.
set -euo pipefail
install -d -m 0700 -o postgres -g postgres /var/lib/postgresql/tls
install -m 0644 -o postgres -g postgres /run/tls-src/tls.crt /var/lib/postgresql/tls/tls.crt
install -m 0600 -o postgres -g postgres /run/tls-src/tls.key /var/lib/postgresql/tls/tls.key
exec docker-entrypoint.sh "$@"

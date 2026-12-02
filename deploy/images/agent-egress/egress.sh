#!/bin/sh
# Installs the agent's default-deny egress policy, then signals readiness.
# Allowed initiated connections: Gateway (MCP), Keycloak (sign-in), host Ollama (inference port only) and
# the Docker embedded DNS resolver. Everything else, including other host ports, LAN, internet, Broker,
# Governance, Vault, PostgreSQL, OPA and all telemetry services, is dropped. (Agent metrics are PULLED by
# Prometheus through the inbound rule below; the agent pushes no telemetry.)
# IPv6 is dropped entirely. If any rule cannot be installed the script exits and the agent never starts.
set -eu

resolve() {
  addr=""
  for i in $(seq 1 30); do
    addr=$(getent hosts "$1" | awk '{print $1}' | grep -v ':' | head -n1 || true)
    [ -n "$addr" ] && break
    sleep 1
  done
  [ -n "$addr" ] || { echo "cannot resolve $1" >&2; exit 1; }
  echo "$addr"
}

GATEWAY=$(resolve gateway)
KEYCLOAK=$(resolve keycloak)
OLLAMA=$(resolve host.docker.internal)

iptables -F OUTPUT
iptables -F INPUT
iptables -P OUTPUT DROP
iptables -P INPUT DROP
iptables -P FORWARD DROP
iptables -A OUTPUT -o lo -j ACCEPT
iptables -A INPUT -i lo -j ACCEPT
iptables -A OUTPUT -m conntrack --ctstate ESTABLISHED,RELATED -j ACCEPT
iptables -A INPUT -m conntrack --ctstate ESTABLISHED,RELATED -j ACCEPT
iptables -A OUTPUT -d 127.0.0.11 -p udp --dport 53 -j ACCEPT
iptables -A OUTPUT -d 127.0.0.11 -p tcp --dport 53 -j ACCEPT
iptables -A OUTPUT -d "$GATEWAY" -p tcp --dport 8443 -j ACCEPT
iptables -A OUTPUT -d "$KEYCLOAK" -p tcp --dport 8443 -j ACCEPT
iptables -A OUTPUT -d "$OLLAMA" -p tcp --dport 11434 -j ACCEPT
# Prometheus may scrape the agent's metrics endpoint (inbound only).
iptables -A INPUT -p tcp --dport 9464 -j ACCEPT
iptables -A OUTPUT -j LOG --log-prefix "agent-egress-drop " --log-level 4 || true
ip6tables -P OUTPUT DROP
ip6tables -P INPUT DROP
ip6tables -P FORWARD DROP

echo "egress policy installed: gateway=$GATEWAY keycloak=$KEYCLOAK ollama=$OLLAMA:11434"
touch /tmp/egress-ready
exec tail -f /dev/null

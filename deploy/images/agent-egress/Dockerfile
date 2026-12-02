# Operator-controlled egress enforcement for the demonstration agent (ADR-11.02 #5, ADR-11.04 #3).
# This container OWNS the network namespace that the agent joins. It alone holds NET_ADMIN, installs a
# default-deny packet filter before the agent starts, and then idles. The agent container itself has no
# capabilities and cannot change these rules.
FROM alpine:3.22@sha256:49340b346798875b5592e5d420241f2f9cfba5f47e62ebb1446a1b34734e898f
RUN apk add --no-cache iptables ip6tables bind-tools
COPY egress.sh /usr/local/bin/egress.sh
RUN chmod 0555 /usr/local/bin/egress.sh
ENTRYPOINT ["/usr/local/bin/egress.sh"]

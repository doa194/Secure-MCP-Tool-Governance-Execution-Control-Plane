# Readiness probe document. Governance evaluates it to read OPA's decision provenance, i.e. the bundle
# revision that is ACTUALLY loaded, before opening the security gate.
package securemcp.meta

import rego.v1

ready := {"contract_version": 1, "ready": true}

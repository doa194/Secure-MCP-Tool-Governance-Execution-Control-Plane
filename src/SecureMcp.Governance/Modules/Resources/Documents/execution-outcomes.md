# Execution outcomes

| Outcome | Meaning |
|---|---|
| `completed` | The protected target confirmed the effect. |
| `denied` | Policy refused the request. Nothing was executed. |
| `pending_approval` | Waiting for an eligible human reviewer. Nothing was executed yet. |
| `accepted` | Admitted for execution; the result is not known yet. |
| `failed` | The target reported a failure; known partial effects are described when available. |
| `uncertain` | The outcome could not be established. The operation may have taken effect and is never retried automatically. |
| `unavailable` | A required dependency was unavailable. Nothing was executed. |
| `cancelled` | Cancelled before execution. |

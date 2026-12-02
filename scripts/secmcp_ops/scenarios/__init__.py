"""Scenario runner: `python scripts/manage.py scenarios run --suite <smoke|security|faults|agent|all>`."""
from __future__ import annotations

import datetime as dt
import json

from . import catalogue  # noqa: F401 - registers the scenarios
from .framework import SCENARIOS, Context, run


def register(sub) -> None:
    parser = sub.add_parser("scenarios", help="list or run operational/security scenarios against the running stack")
    actions = parser.add_subparsers(dest="scenario_action", required=True)
    actions.add_parser("list", help="show the scenario catalogue").set_defaults(fn=_list)
    p = actions.add_parser("run", help="run a suite or selected scenarios and write an evidence package")
    # "recovery" replaces live platform state (backup -> in-place restore) and is never part of "all".
    p.add_argument("--suite", default="smoke", choices=["smoke", "security", "faults", "agent", "all", "recovery"])
    p.add_argument("--id", action="append", default=[], help="run only these scenario ids (repeatable)")
    p.add_argument("--agent-repetitions", type=int, default=1, help="repetitions per real-model scenario")
    p.set_defaults(fn=_run)


def _list(_args) -> None:
    for s in SCENARIOS:
        print(f"{s.id:<8} {s.family:<14} {','.join(s.suites):<28} {s.title}")


def _run(args) -> bool:
    from .evidence import write_package
    selected = [s for s in SCENARIOS if (s.id in args.id if args.id else args.suite in s.suites)]
    ctx = Context()
    ctx.agent_repetitions = max(1, args.agent_repetitions)
    started = dt.datetime.now(dt.timezone.utc)
    print(f"running {len(selected)} scenario(s)" + ("" if args.id else f" from suite '{args.suite}'"))
    results = run(selected, ctx, lambda line: print("  " + line, flush=True))
    package = write_package("selected" if args.id else args.suite, {"ids": args.id, "agentRepetitions": ctx.agent_repetitions}, results, started)
    counts: dict[str, int] = {}
    for r in results:
        counts[r["status"]] = counts.get(r["status"], 0) + 1
    print(json.dumps(counts), "evidence:", package)
    return all(r["status"] == "passed" for r in results)

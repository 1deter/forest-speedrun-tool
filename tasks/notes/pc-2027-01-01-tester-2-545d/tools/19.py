import json
aid="a-b0268c0ba91ccb1d"; M=r.shared("run_report").marks(r,aid); show("events",[[e[0],e[2]] for e in M["events"]]); show([ (json.dumps(x))[:200] for x in M["buildings"]])
t=(e2e.CONFIG/"run-reports"/"attempt-20270101_021436.log").read_text("utf-8",errors="ignore"); show([l[:160] for l in t.splitlines() if "tick" in l.lower() or "item" in l.lower() or "|57" in l][:12])

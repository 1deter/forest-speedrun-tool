show("row",g.run("setting perf.gameloads",errors_ok=True)[0].lines[:3]); show("tabs",[x for x in g.run("tab",errors_ok=True)[0].lines][:3]); w.open_runs(r); show([t for t in texts("21-t")][:8]); g.run("tab close")
ent("unbind x"); show(L.state(r)["said"]); shut(); show(CF.read_text("utf-8-sig"))
b("call player Transform.get_position")

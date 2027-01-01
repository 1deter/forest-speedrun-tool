b("player"); S_=r.shared("side_by_side"); ls=g.run("type PickUp 120 max=300",errors_ok=True)[0].lines; import collections,re
show(len(ls),ls[:2],[l[:140] for l in ls if "tick" in l.lower()][:4]); k=r.mark()
if not S_.nearest(r,"PickUp",120,"stick"): g.run("call static:TheForest.DebugConsole Instance._spawnpickup 57","wait 1",errors_ok=True); show([l[:140] for l in g.run("type PickUp 8 max=50",errors_ok=True)[0].lines])
pic("11-a")

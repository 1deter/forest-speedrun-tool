g.run("set player Transform.position 441.3,71.9,643.1","wait 5"); S_=r.shared("side_by_side")
ls=g.run("type PickUp 150 max=300",errors_ok=True)[0].lines; show(len(ls),[l[:150] for l in ls if "tick" in l.lower()][:4],[l[:110] for l in ls[:4]])
show([x.lines[:2] if x.ok else x.error for x in g.run("type DebugConsole","types DebugConsole",errors_ok=True)])
pic("12-a")

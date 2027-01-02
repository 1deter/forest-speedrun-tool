# the ways into Cave 2: what stands within 40 m of its inner door, and the entrances' managers
g.run("release all")
for w_ in ("CaveDoor","CaveTriggers","caveEntranceManager"):
    o=[]
    for l in g.run("type %s all max=60"%w_,errors_ok=True)[0].lines:
        a=S.PLACE.search(l)
        if a:
            p=[float(v) for v in a.groups()]; d=math.dist(p,(-186.83,53.45,1011.4)); o.append((round(d),l.strip()[:110]))
    show(w_,sorted(o)[:4])
show("deaths so far", vl("get %s Stats.DeathCount"%LP) if "vl" in globals() else "")

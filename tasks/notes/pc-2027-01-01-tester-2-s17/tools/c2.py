r.cheats(GodMode=True,NoEnemies=False); g.run("set static:TheForestAtmosphere Instance.TimeOfDay 30")
def fams():
    o=[]
    for l in g.run("type spawnMutants 3000 max=60",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if not h or not a: continue
        v=[S.value(q) if not q.error else "E" for q in g.run(*["get %s spawnMutants.%s"%(h.group(1),k) for k in ("sleepingSpawn","spawnInCave","allMembers.Count")],errors_ok=True)]
        if v[1]!="True" and v[2] not in ("0","E"): o.append((h.group(1),tuple(float(z) for z in a.groups()),v[0],v[2]))
    return o

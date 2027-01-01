for l in g.run("type spawnMutants 60 max=6",errors_ok=True)[0].lines:
    h=re.match(r"\s*(#-?\d+)\s+(\S+)",l)
    if h: show(l.strip()[:60]); b("get %s spawnMutants.allMembers.Count"%h.group(1),*["get %s spawnMutants.allMembers[%d].transform.position"%(h.group(1),i) for i in range(2)])
g.run("restore %s-src"%SV,"wait 8",errors_ok=True,timeout=90); show("one more Quick load",[(h,n[:22],p) for h,n,p in enemies(150)]); b("get static:UnityEngine.Time time","get %s PlacedTime"%SP)

g.run("release all","restore %s-src load"%SV,"wait 6",errors_ok=True,timeout=300); world("after a Full load")
for l in g.run("type spawnMutants 60 max=8")[0].lines:
    h=re.match(r"\s*(#-?\d+)\s+(\S+)",l)
    if not h: continue
    q=g.run("get %s spawnMutants.allMembers.Count"%h.group(1),"get %s spawnMutants.pale"%h.group(1),errors_ok=True); show(l.strip()[:120],S.value(q[0]))

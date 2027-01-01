def world(tag): show("  ",tag,"spawners",amounts(),"bodies",[(h,n[-10:],[round(c,1) for c in p]) for h,n,p in enemies(150)])
world("as left"); show([l.strip()[:110] for l in g.run("type spawnMutants 60 max=6",errors_ok=True)[0].lines])
loaded("full-after",SV,CV); g.run("wait 1"); world("after the Full load"); show([l.strip()[:110] for l in g.run("type spawnMutants 60 max=6",errors_ok=True)[0].lines])

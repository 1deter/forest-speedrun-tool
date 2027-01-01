for l in g.run("type SpawnMutantGlobalDataBinding 60 max=8",errors_ok=True)[0].lines:
    h=re.match(r"\s*(#-?\d+)\s",l)
    if h: show(l.strip()[:80],"_dataKey",S.value(g.run("get %s SpawnMutantGlobalDataBinding._dataKey"%h.group(1),errors_ok=True)[0]))
g.run("release all","restore ql26 load","wait 1",errors_ok=True,timeout=300); g.run("restore %s-src load"%SV,"wait 7",errors_ok=True,timeout=300); world("fresh")
for l in g.run("type SpawnMutantGlobalDataBinding 60 max=8",errors_ok=True)[0].lines:
    h=re.match(r"\s*(#-?\d+)\s",l)
    if h: show(l.strip()[:80],"_dataKey",S.value(g.run("get %s SpawnMutantGlobalDataBinding._dataKey"%h.group(1),errors_ok=True)[0]))
slay(skin()); g.run("wait 8","tp 545 56 -13 270","wait 12",errors_ok=True,timeout=60); show("outside: IsInCaves",S.value(g.run("get static:TheForest.Utils.LocalPlayer IsInCaves")[0]),caves(),"bodies within 300 m",len(enemies(300)))
ql("q9 from outside"); kinds(); pic("c12-q9")

g.run("release all","restore ql26 load","wait 2",errors_ok=True,timeout=300); b("get player Transform.position"); g.run("tp -553 -2.6 844","wait 6",errors_ok=True,timeout=60); world("cave after a Full load of ql26")
show([l.strip()[:110] for l in g.run("type spawnMutants 60 max=8")[0].lines])

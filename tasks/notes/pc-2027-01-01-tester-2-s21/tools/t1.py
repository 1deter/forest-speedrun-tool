r.cheats(GodMode=True,NoEnemies=True); g.run("tab close","wait 0.3"); show("paused menu",o4x.is_open(r) if (o4x:=r.shared("41_game_options")) else 0)
r.undo("set %s SpikeMs %s"%(FT,g.get(FT,"SpikeMs"))); g.run("set %s SpikeMs 20"%FT); show("applied?",[S.value(q) if not q.error else q.error for q in g.run("get %s CaveSweepsSkipped"%SW,errors_ok=True)],priv())
trip("off 1"); trip("off 2")

import math
r._undo=[u_ for u_ in r._undo if "_radius" not in str(u_)]
g.run("tp %.2f %.2f %.2f 270"%(F.X,95.2,F.Z),"wait 3",errors_ok=True); y=lp.calm(r); show("at",lp.here(r),g.get(lp.ME,"IsInCaves"))
r.cheats(GodMode=True,NoEnemies=False)
r.shared("run_report").spawn(r,"armsy",(F.X-9,y,F.Z)); g.run("wait 1.5")
sel_=sb.nearest(r,"CapsuleCollider",25); show([ (a_[0],str(a_[1:])[:90]) for a_ in sel_][:8]); pic("c6"); end()

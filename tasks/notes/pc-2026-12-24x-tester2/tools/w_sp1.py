from ob import *
"""a spot run with a wall, a floor and stairs finished"""
M="OverlayPlugin._host._modules[practicerun]"; X,Z=650,-693; ID="t507-ghost"; m=t.log.mark()
s=(X,160.0,Z); e_=(X,190.0,Z)
e2e.segments(t,"\n[segment]\nid       = %s\nname     = t507 ghost\ncategory = e2e\nspawn    = 650 95.1 -701 0 0\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish\n"%((ID,)+s+e_))
R("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","select "+ID,"go "+ID,"wait 2","tp %.2f %.2f %.2f 0"%s,"wait .5"); print("running",G.get(P,M+"._timer.Run.Recorder.Elapsed"))
put("WallEx",X+8,Z+4,8,9,True,2.2,X+2); put("Floor",X,Z+26,11,18,True,9); put(ARG[0],X-12,Z+16,4,8,True,9)
R(probe("Away"),probe("Stand",X-4,Z-12,0),"wait .8","shot g_run",probe("Drawn",X,Z+16,30,D+"out/g_run.txt"),"tp %.2f %.2f %.2f 0"%e_,"wait .8"); shots(Path(D+"shots"),["g_run"])
print("finished",t.log.wait(r"finished in (\S+)",m,15,"finish").group(0)); print("\n".join(l[25:230] for l in t.log.since(m).splitlines() if re.search("Replay: |Replay buildings|xception",l)))

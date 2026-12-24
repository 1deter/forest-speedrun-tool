from ob import *
"""x_gate.py: a short spot run in which a gate is finished, opened and shut"""
M="OverlayPlugin._host._modules[practicerun]"; ID="t507-gate"; m=t.log.mark(); X,Z=638,-704
R("call %s %s._timer.AbortRun"%(P,M))
if not e2e.in_game(G): e2e.load_slot(t,5)
s=(650,160.0,-693); e_=(650,190.0,-693)
e2e.segments(t,"\n[segment]\nid       = %s\nname     = t507 gate\ncategory = e2e\nspawn    = 650 95.1 -701 0 0\nstart    = zone %.2f %.2f %.2f 3.00\nend      = zone %.2f %.2f %.2f 3.00\nsplit    = Finish\n"%((ID,)+s+e_))
el=lambda:float(str(G.get(P,M+"._timer.Run.Recorder.Elapsed")).split()[0])
R("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close","select "+ID,"go "+ID,"wait 1.5","tp %.2f %.2f %.2f 0"%s,"wait .5"); print("t",el())
put("WallDefensiveGate",X,Z,4,8,True,9); R(probe("Stand",X,Z-8,0),"wait .5"); T=[el()]; R("shot g0")
b=R("type WallDefensiveGate 25")[0].lines; print(b[:4]); hs=[re.search(r"#-?\d+",l).group(0) for l in b if re.search(r"#-?\d+",l) and "inactive" not in l]
for a,n in (("true","g1"),("false","g2")):
    r=R("call %s WallDefensiveGate.ToggleDoorStatusAction %s"%(hs[0],a))[0]; print(a,r.lines[:1],r.error); R("set %s WallDefensiveGate._alpha 0"%hs[0],"set %s WallDefensiveGate._currentAction %s"%(hs[0],"Closing" if a=="true" else "Openning"),"set %s WallDefensiveGate.enabled true"%hs[0],"wait .1","shot %sa"%n,"wait 1.5","shot "+n); T.append(el())
R("tp %.2f %.2f %.2f 0"%e_,"wait .8"); sheet(["g0","g1a","g1","g2a","g2"]); print("times",T)
print("\n".join(l[25:230] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("finished|Replay: |Replay part|xception",l))[-1200:])

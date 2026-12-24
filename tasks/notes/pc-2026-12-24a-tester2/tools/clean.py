from br import *; M=G.mod(ab.RECORDER)
for _ in range(3):
    if G.get("static:UnityEngine.Time","timeScale")!="1" and G.get(P,M+"._camOn")!="True": G.run("press Esc","wait 1")
    if G.get(P,M+"._camOn")=="True": G.run("press Esc","wait 1") if G.get("static:UnityEngine.Time","timeScale")=="0" else None; G.run("call %s %s.ToggleReplayCamera"%(P,M),"wait 2")
print("scale",G.get("static:UnityEngine.Time","timeScale"),"cam",G.get(P,M+"._camOn"),G.run("shot cl")[0].error)

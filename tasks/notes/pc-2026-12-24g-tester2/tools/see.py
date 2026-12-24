import n; from n import *
M_=G.mod(ab.RECORDER); C_=M_+"._clock"
go("tab close","select "+ab.SPOT,"wait .5","call %s %s.ToggleReplayCamera"%(P,M_),"wait 3",q=True); print("on",G.get(P,M_+"._camOn"))
go("set %s %s._camView FirstPerson"%(P,M_),"set %s %s.Paused true"%(P,C_),q=True); N=[]
for i,T in enumerate((23.6,23.95,24.3,24.6)): go("set %s %s.T %.2f"%(P,C_,T),"wait .7","shot q%d"%i,q=True); N.append("q%d"%i)
r=G.run("find ForestOverlay_Part","get camera Camera.cullingMask",errors_ok=True)
for b in r: print(b.cmd,(b.lines or [b.error])[:3])
pic(*N,cols=2,w=800)

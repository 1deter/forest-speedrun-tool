from ob import *
"""zz8p.py <index> <tag>: play one recording of the list, three pictures"""
M="OverlayPlugin._host._modules[practicerun]"; C=M+"._clock"; i,tag=ARG; m=t.log.mark()
R("call %s %s.WatchRecording %s"%(P,M,i),"wait 2"); [time.sleep(.3) for _ in range(30) if G.get(P,M+"._camOn")!="True"]
D_=float(str(G.get(P,C+".Duration")).split()[0]); print("dur",D_)
for k,a in enumerate((.3,D_*.6,D_-.3)): R("set %s %s._camSnap true"%(P,M),"set %s %s.T %.2f"%(P,C,a),"set %s %s.Paused true"%(P,C),"wait .7","shot %s%d"%(tag,k)); print(k,G.get(P,C+".T"))
sheet([tag+str(k) for k in range(3)],3,tag+".jpg"); R("call %s %s.ToggleReplayCamera"%(P,M),"wait 1")
print("\n".join(l[25:200] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("building|xception|watching",l)))

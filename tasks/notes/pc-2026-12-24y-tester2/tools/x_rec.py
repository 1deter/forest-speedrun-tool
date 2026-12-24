from ob import *
"""x_rec.py: RECORD with no run on, a wall placed and finished, Done"""
M="OverlayPlugin._host._modules[practicerun]"; m=t.log.mark(); X,Z=634,-676
R("call %s %s._timer.AbortRun"%(P,M),"wait .3",probe("Stand",X-4,Z-9,0),"wait .6"); print("run",G.get(P,M+"._timer.Run.Recorder.State"))
R("call %s %s.ToggleRecording"%(P,M),"wait 1"); print("rec",G.get(P,M+".Recording"))
put("WallEx",X,Z,8,9,True,9); R("shot k0","wait 1"); R("call %s %s.ToggleRecording"%(P,M),"wait 1"); print("rec",G.get(P,M+".Recording"))
R("call %s %s.WatchRecording 0"%(P,M),"wait 2"); [time.sleep(.3) for _ in range(40) if G.get(P,M+"._camOn")!="True"]
C=M+"._clock"; D_=float(str(G.get(P,C+".Duration")).split()[0]); print("dur",D_)
for i,a in enumerate((.5,D_*.55,D_-.8)): R("set %s %s._camSnap true"%(P,M),"set %s %s.T %.2f"%(P,C,a),"set %s %s.Paused true"%(P,C),"wait .7","shot k%d"%(i+1))
R(probe("Drawn",X,Z,14,D+"out/k.txt")); sheet(["k0","k1","k2","k3"],2)
print("\n".join(l[25:250] for l in t.log.since(m).splitlines() if "Bridge #" not in l and re.search("Replay|Recording|xception|abort|finished",l))[-2500:])

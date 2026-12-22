"""sw2.py <view>: WATCH swim.run whole: clock times of the clicks (probe polled), grabs on the run's clock"""
from lt import *
SP="static:ForestOverlay.Game.SoundProbe"; v=sys.argv[1]; tag=sys.argv[2]
R(["call %s Begin"%SP]); p=won("zzsw"); R(["call %s.SetView %s"%(PR,v)]); g=Grab(); a,t=clk(); off=t-a; last={}; t0=time.time()
Y=[(float(l.split("|")[1]),int(l.split("|")[2])) for l in open("../runs/swim.run",encoding="utf-8",errors="replace") if l.startswith("y|")]; N=[l.split("|")[1] for l in open("../runs/swim.run",encoding="utf-8",errors="replace") if l.startswith("yn|")]
SN=PR+"._sounds"; prev=(0,0.)
while True:
    x=[float(z) for z in re.findall(r" = ([\d.]+)",R(["get %s._played"%SN,"get %s.T"%CK]))]; c,T=int(x[0]),x[1]
    for k in range(prev[0],c):
        if "lighter_on" in N[Y[k][1]] or "water" in N[Y[k][1]]: print("%2d %-14s run %.2f  replay between %.2f and %.2f"%(k,N[Y[k][1]].split("/")[-1],Y[k][0],prev[1],T))
    prev=(c,T)
    if T>40.3 or time.time()-t0>50: break
x=""
g.end(tag,off); R(["call %s End"%SP]); key(ESC); time.sleep(1); print("\n".join(l[:260] for l in log(p,"Held|sounds|could not|xception|rror|camera: (on|off)")))

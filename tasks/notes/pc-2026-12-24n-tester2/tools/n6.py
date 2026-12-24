"""drag the bar over 1 km back and forth (T moved every frame or so, as a drag does), ESC, asked again, save, load, zones"""
import sys; W=sys.argv[1]
from z import *
if W=="a":
    slot_back(); R("go zze","wait 3","select zze","tab close"); cmpbest("Last"); snap("d0"); plants("d0"); m=mark(); watch(); D=float(str(g(C+".Duration")).split()[0]); play(True)
    seq=[D*(.03+.94*(k/24.0 if k<=24 else 2-k/24.0 if k<=48 else k/24.0-2)) for k in range(73)]
    l=[]
    for v in seq: l+=["set %s %s._camSnap true"%(P,M),"set %s %s.T %.2f"%(P,C,v),"wait 0.06"]
    R(*l,timeout=60); R("shot dr"); print("T",T(),"cam",G.get("camera","Transform.position")); esc(); t0=time.time()
    while time.time()-t0<25 and "asked again" not in open(LOGF,"rb").read()[m:].decode("utf8","replace"): time.sleep(.5)
    print("asked again after %.1f s"%(time.time()-t0)); snap("d1"); diff("d0","d1"); t1=time.time(); R(*save_lines(slot())); saved(t1); since(m); shot("dr")
if W=="b":
    load(); R("go zze","wait 3"); snap("d2"); plants("d2"); diff("d0","d2"); pdiff("d0","d2")

"""bb.py <steps>: r = RESTART 0.3 s after the WATCH click, p = plain restart; counts cannibals and babies"""
from ax import *
MC="static:TheForest.Utils.Scene MutantControler."
def bc(l):
    t=R(["get %s%s.Count"%(MC,k) for k in("activeCannibals","activeBabies","activeInstantSpawnedCannibals","activeWorldCannibals","activeNetCannibals")]); print("%-26s"%l,"cannibals, babies, instant, world, net:",re.findall(r"Count = (\d+)",t),flush=True)
if __name__!="__main__": sys.argv=sys.argv[:1]
else: bc("start")
for a in sys.argv[1:]:
    if a=="p": R(["restart zzt119w","wait 6"]); bc("plain restart"); continue
    p=start("zzt119w",207,float(a[2:] or .3),False); key(F2); time.sleep(.35); ck(871,506); time.sleep(3); bc("  +3 s"); time.sleep(3); S("bb%d"%N[0],w=960); N[0]+=1
    print([x[-40:] for x in log(p,"camera: off")]); bc("RESTART in a replay"); print("   "+"\n   ".join(x[:300] for x in log(p,"nemyKeeper|live enem|xception|actors:")))

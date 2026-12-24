"""cr.py <state> <settings e.g. GMSGMS> [start no]: one door entry each; file cr/<state>_<n><set>.txt; prints one row an entry"""
import sys,re,time,os
sys.path.insert(0,r"C:\Users\user\AppData\Local\Temp\claude\s\765247320262\scratchpad\r\mp")
from br import bridge,blocks,mem,log_size,log_since
D="C:/Users/user/AppData/Local/Temp/claude/s/765247320262/scratchpad/r/"
TAIL=float(os.environ.get("TAIL","7"))
def load():
    if "returned" in bridge(["call static:Ctl1 Left"]): return
    print(re.findall(r"(?:returned|error).*",bridge(["call static:System.Reflection.Assembly LoadFrom "+D+"ctl/out/Ctl1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear","call static:Ctl1 Left"]))[-1])
def rows(f):
    L=open(f).read().split("\n"); return L[0],[[float(x) for x in l.split()] for l in L[1:] if l]
def ana(f):
    h,r=rows(f); r0=r[0]; i1=[i for i,x in enumerate(r) if int(x[11])&1]
    e=i1[-1]+1 if i1 else None; m=None
    if e is not None and e<len(r):
        for i in range(e,len(r)):   # first frame moved sideways by the key after the entry's end
            if ((r[i][6]-r[i-1][6])**2+(r[i][8]-r[i-1][8])**2)**.5>1e-3 and int(r[i][11])&2: m=i; break
    d=lambda i,k:(r[i][k]-r0[k]) if i is not None and i<len(r) else -1
    sp=[(round(1000*r[i][4]),round(r[i-1][1]-r0[1],2)) for i in range(1,len(r)) if r[i][4]>=.05]
    c=[i for i,x in enumerate(r) if int(x[11])&16]
    return dict(maxdt=h.split("=")[1],end=d(e,1),ctl=d(m,1),run=d(m,5),game=d(m,3),runend=d(e,5),spikes=sp,cave=d(c[0],1) if c else -1,n=len(r))
if __name__=="__main__":
    st,seq=sys.argv[1],sys.argv[2]; k=int(sys.argv[3]) if len(sys.argv)>3 else 1; load()
    for s in seq:
        f=D+"cr/%s_%02d%s.txt"%(st,k,s); p=log_size()
        t=bridge(["restart s-17120000000a","call static:Ctl1 Sw MergeAssetUnloads %s"%("false" if s=="G" else "true"),"call static:Ctl1 Sw CaveEntrySkipSweep %s"%("true" if s=="S" else "false"),"wait 3.5","call static:Ctl1 Arm %s %.1f false"%(f,TAIL),"axis Vertical 1 %.1f"%(TAIL+5),"wait 2.7","press Take","wait %.1f"%(TAIL+.4),"call static:Ctl1 Left","axis Vertical off","get static:UnityEngine.Time timeScale"],90)
        if k==1 or "armed" not in t: print([l[:170] for l in t.splitlines() if re.search("returned|error|estart",l)])
        try: a=ana(f)
        except Exception as x: print(f,"no file",x); continue
        print("%s %02d%s maxdt %s cave %.3f end %.3f/%.3f CTL %.3f run %.3f game %.3f spikes %s priv %.0f n %d"%(st,k,s,a["maxdt"],a["cave"],a["end"],a["runend"],a["ctl"],a["run"],a["game"],a["spikes"],mem()[0],a["n"])); sys.stdout.flush(); k+=1
        for l in log_since(p,r"Performance: |xception"): print("   ",re.sub(r"^\[Info\s*:ForestOverlay\] ","",l)[:170])

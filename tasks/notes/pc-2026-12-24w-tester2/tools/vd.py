"""vd.py <A|B> <seq of 1/0> [start no]: one vault door each; rows to t72/out/<state>_<n>_<on|off>.txt"""
import sys; ARG=sys.argv[1:]; sys.argv=["x","none"]
from lib import *
D="C:/ForestCopies/t72/"; ID="e2e-vault"; LOGF=Path(r"C:\ForestCopies\2\BepInEx\LogOutput.log")
def R(*l,**k): return G.run(*l,errors_ok=True,**k)
def ln(b): return (b.error and "ERR "+b.error) or " ".join(b.lines)[-160:]
def dll():
    if R("call static:Ctl2 Left")[0].error: R("call static:System.Reflection.Assembly LoadFrom "+D+"ctl/out/Ctl2.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
def spot():
    p=e2e.CONFIG/"segments"/"e2e.txt"
    if not p.exists() or ID not in p.read_text(encoding="utf-8"):
        e2e.segments(t,"[segment]\nid       = %s\nname     = e2e vault\ncategory = e2e\nspawn    = 50.30 -383.00 1324.80 0.00 0.00\nstart    = zone 50.30 -383.00 1324.80 1.50\nend      = zone 50.30 -300.00 1324.80 1.00\nsplit    = Finish"%ID)
def newgame():
    if G.status().get("scene")!="TitleScene": e2e.to_title(t)
    h=re.search(r"#-?\d+",R("type TitleScreen")[0].lines[0]).group(0); r=R("call %s TitleScreen.OnSinglePlayer"%h,"wait 1","call %s TitleScreen.OnNewGame Normal"%h)
    t0=time.time()
    while not e2e.in_game(G):
        if time.time()-t0>120: sys.exit("no new game: %s"%[ln(b) for b in r])
        time.sleep(1)
    R("wait 1","press Jump")
    while "World" not in ln(R("get static:TheForest.Utils.LocalPlayer Inventory.CurrentView")[0]):
        if time.time()-t0>70: sys.exit("no control")
        time.sleep(1)
    print("  new game, control after %.0f s"%(time.time()-t0),flush=True)
def ana(f):
    L=f.read_text().split("\n"); r=[[float(x) for x in l.split()] for l in L[1:] if l]; r0=r[0]; F=lambda i:int(r[i][11])
    cut=[i for i in range(len(r)) if F(i)&64]; a,e=(cut[0],cut[-1]+1) if cut else (None,None); m=None
    if e is not None:
        for i in range(max(e,1),len(r)):
            if ((r[i][6]-r[i-1][6])**2+(r[i][8]-r[i-1][8])**2)**.5>1e-3 and F(i)&2: m=i; break
    d=lambda i,k:round(r[i][k]-r0[k],3) if i is not None and i<len(r) else None
    lab=[i for i in range(len(r)) if F(i)&128]
    return dict(maxdt=L[0].split("=")[1],cut_start=d(a,1),lab_in=d(lab[0],1) if lab else None,cut_end=d(e,1),ctl=d(m,1),game_cut_end=d(e,3),game_ctl=d(m,3),run_cut_end=d(e,5),run_ctl=d(m,5),spikes=[(round(1000*r[i][4]),round(r[i-1][1]-r0[1],2)) for i in range(1,len(r)) if r[i][4]>=.05],n=len(r))
if __name__=="__main__":
    st,seq=ARG[0],ARG[1]; k=int(ARG[2]) if len(ARG)>2 else 1; dll()
    for s in seq:
        on=s=="1"; f=Path(D+"out/%s_%02d_%s.txt"%(st,k,"on" if on else "off")); m=t.log.mark()
        if st=="B": newgame(); time.sleep(3)
        else: R("restore vault-door load","wait 4",timeout=300)
        spot(); shot="vd_%s%02d"%(st,k)
        b=R("tab close","select "+ID,"restart "+ID,"wait 1","set static:Cheats GodMode true","call static:TheForest.Utils.LocalPlayer Inventory.AddItem 210 1 true false null",
          "set static:ForestOverlay.Game.EndgameLoader _inRuns "+("true" if on else "false"),"tp 50.3 -383.0 1328.8 0","wait 3","get static:UnityEngine.Time maximumDeltaTime","call static:ForestOverlay.Game.EndgameLoader LabLoaded",
          "get static:ForestOverlay.Game.EndgameLoader _inRuns","get static:ForestOverlay.Game.EndgameLoader _forRestores","get %s %s.Run.Status"%(P,G.mod("runtimer")),"get player Transform.position","shot "+shot+"a",timeout=120)
        print("== %s %02d %s"%(st,k,"ON" if on else "OFF")," | ".join(ln(x) for x in b[1:3]+b[9:]),flush=True)
        c=R("call static:Ctl2 Arm %s 22 false"%f.as_posix(),"axis Vertical 1 30","wait .3","press Take","wait 22.5","call static:Ctl2 Left","axis Vertical off","shot "+shot+"b",timeout=120)
        print("  ",ln(c[0]),"|",ln(c[5]))
        shots(Path(D+"shots"),[shot+"a",shot+"b"])
        try: print("  ",ana(f))
        except Exception as x: print("   no result",x)
        for l in t.log.since(m).splitlines():
            if re.search(r"endgame load|loaded in the background|vault-door|xception",l) and "playFMOD" not in l and "Bridge #" not in l: print("   log",l.split("]",1)[-1][:230])
        sys.stdout.flush(); k+=1

"""eyes.py <repo> <outfolder> <phase...>: one run of its own kept on disk; phases rec, eye, far.
rec: builds (all or --only), shots of EYES from the runner's own eyes. eye: the replay at the same moments, same eyes (save loaded again).
far: the free camera 100 m off, then 65 m, then 12 m; how much of each building the replay has drawn."""
import importlib.util as u,sys,json,shutil,time
from pathlib import Path
R=Path(sys.argv[1]).resolve(); OUTF=Path(sys.argv[2]).resolve(); PH=sys.argv[3].split(","); ONLY=sys.argv[4:] or None
sys.path.insert(0,str(R/"scripts")); import e2e
s=u.spec_from_file_location("ab",str(R/"scripts/all-blueprints.py")); ab=u.module_from_spec(s); s.loader.exec_module(ab)
OUTF.mkdir(parents=True,exist_ok=True)
sp=OUTF/"spot.txt"
if "rec" in PH: sp.write_text(ab.SPOT)
ab.SPOT=sp.read_text(); e2e.SLOT=5
EYES=("Church","Tower","LogCabin","RabbitTrap","LogSled","Cross","FirePlace","RaftEx","HouseBoat","TrapSpikedWall","Crane","TreePlatform","HangGlider","Swap_AnimalTrap","FireStand","Raft")
BR=e2e.CONFIG/"bridge"
class A: slot=5; only=ONLY; at=None; reach=240
g=e2e.Game(); t=e2e.Context(g,e2e.Log(),None); T=ab.Test(t,OUTF,A)
def keep(names):
    for n in names:
        p=BR/(n+".png")
        for _ in range(20):
            if p.exists(): break
            time.sleep(.2)
        if p.exists(): shutil.copy(p,OUTF/(n+".png"))
        else: print("no picture",n)
_look=ab.Test.look
def fresh_world():
    if e2e.in_game(g): e2e.to_title(t)
    e2e.load_slot(t,5)
    g.run("set static:Cheats GodMode true","set static:Cheats InfiniteEnergy true","set static:Cheats NoEnemies true","set static:Cheats Creative true","call %s %s._timer.SelectComparison Best"%(e2e.PLUGIN,T.run_module))
if "rec" in PH:
    class G2:                                   # a shot right after each look of an EYES kind
        def __init__(s,g): s.g=g
        def __getattr__(s,k): return getattr(s.g,k)
        def run(s,*lines,**kw):
            out=[];n=[]
            for l in lines:
                out.append(l)
                if " Drawn " in l:
                    f=l.rsplit("/",1)[1].split(".")
                    if f[0] in EYES and f[2] in("blueprint","built","used"):
                        n.append("run_%s_%s"%(f[0],f[2])); out+=["shot "+n[-1]]
            r=s.g.run(*out,**kw); keep(n)
            return [b for b in r if not b.cmd.startswith("shot ")]
    fresh_world(); T.g=G2(g); T.spread(); T.spot(); T.run(); T.g=g; T.save()
    (OUTF/"field.json").write_text(json.dumps({"plots":T.plots,"width":T.width,"order":T.order,"centre":T.centre,"start":T.start,"end":T.end}))
    seg=e2e.CONFIG/"segments"/"e2e.txt"; shutil.copy(seg,OUTF/"segments-e2e.txt")
    print(T.data.get("recorder"))
F=json.loads((OUTF/"field.json").read_text()); T.plots={k:tuple(v) for k,v in F["plots"].items()}; T.width=F["width"]; T.order=F["order"]; T.centre=tuple(F["centre"])
T.data=json.loads((OUTF/"results.json").read_text()); K=T.data["kinds"]
good=[n for n in T.order if not K[n].get("fail")]
M=T.run_module; P=e2e.PLUGIN; clock=M+"._clock"
if "eye" in PH or "far" in PH:
    if "same" not in PH: fresh_world()
    T.stop(); g.run("set %s %s._camView FirstPerson"%(P,M)); T.watch("fresh",[])
if "eye" in PH:
    for n in [x for x in EYES if x in good]:
        L=["set %s %s.Paused true"%(P,clock)]; names=[]
        for st in("blueprint","built","used"):
            nm="rep_%s_%s"%(n,st); names.append(nm)
            L+=["set %s %s._camSnap true"%(P,M),"set %s %s.T %.3f"%(P,clock,K[n]["t"][st]),"wait 1.2","shot "+nm,"wait 0.3"]
        g.run(*L,timeout=60); keep(names)
if "far" in PH:
    last=max(k["t"]["after"] for k in K.values() if "t" in k); res={}
    g.run("set %s %s.Paused true"%(P,clock),"set %s %s.T %.3f"%(P,clock,last),"call %s %s.SetView Free"%(P,M),"wait 1")
    ys={}
    for l in (OUTF/"heights.txt").read_text().splitlines():
        a=[float(v) for v in l.split("|")]; ys[a[0],a[1]]=a[2]
    for n in good:
        x,z=T.plots[n]; y=min(ys.items(),key=lambda q:abs(q[0][0]-x)+abs(q[0][1]-z))[1]; L=[]
        for d in(100,65,12):
            f=(OUTF/("far.%s.%d.txt"%(n,d))).as_posix()
            L+=["call %s %s._replayCam.Place %.1f,%.1f,%.1f 12 0"%(P,M,x,y+d*.22,z-d),"wait 0.6",ab.probe("Drawn",x,z,max(9.0,T.width[n]/2+3),f)]
            if n in EYES: L+=["shot far_%s_%d"%(n,d),"wait 0.2"]
        r=g.run(*L,timeout=60,errors_ok=True)
        for b in r:
            if b.error: print(n,b.cmd[:80],b.error)
        if n in EYES: keep(["far_%s_%d"%(n,d) for d in(100,65,12)])
        res[n]=[sum(1 for q in ab.things((OUTF/("far.%s.%d.txt"%(n,d))).read_text(encoding="utf-8")) if q.root.startswith("ForestOverlay")) for d in(100,65,12)]
        print(n,res[n],flush=True)
    (OUTF/"far.json").write_text(json.dumps(res)); print("nothing drawn from 100 m:",[n for n in res if not res[n][0]],"65 m:",[n for n in res if not res[n][1]])

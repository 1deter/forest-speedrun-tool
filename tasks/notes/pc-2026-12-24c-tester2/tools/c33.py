"""c33.py setup | go <gap> | look <gap>: T-1588 33 in one run: a fire from before the run and one built in it, both lit, captured, broken, loaded after gap; stand, shelter stay. In a long gap: a trap sprung and set again, a cabin hit and repaired"""
from b23 import *; import pickle
WANT={"pre":"Fire","first":"Fire","n1":"FireStand","n2":"Shelter","trap":"TrapDeadfall","cabin":"LogCabin"}; PK="c33.pkl"
def cen(kind,x,z,r):
    q=near(kind,x,z,r); return q[0] if q else (None,(x,95,z))
def light(R,a):
    T=R.T; x,z=T.plots[a]; R.do(probe("Stand",x,z-4.5,0),"wait .6"); h,p=near("Fire2",x,z,4)[0]; R.do("call %s Fire2.Action_LightFire"%h,"wait 1"); return p
def cnt(l,p,w): return sum(t.sort=="mesh" and "Pooling" not in t.root and "Nature" not in t.root and "char" not in t.mesh for t in at_(l,p,w))
def steps(q,p,w,t0):
    o=[];last=None
    for c,l in q:
        v=cnt(l,p,w)
        if v!=last: o.append("%+.2f %d"%(c-t0,v)); last=v
    return " | ".join(o)
def mk(d):
    class Q: pass
    S=Q(); S.f=Path(d["f"]); S.T=T=ab.Test(t,S.f,A); S.M=T.run_module; ab.SPOT=d["spot"]
    for k in("plots","width","gate","start","end","centre"): setattr(T,k,d[k])
    R=Rec(S,None); R.c=S.M+"._clock"; return S,T,R
save=lambda d:pickle.dump(d,open(PK,"wb"))
if sys.argv[1]=="none": pass
if sys.argv[1]=="setup":
    with Session("c33",sorted(set(WANT.values()))) as S:
        T=S.T; T.spread(); layout(T,WANT); T.spot(); R=Rec(S,None); C={}
        for a in("n1","n2","trap","cabin","pre"): put(R,a,WANT[a])
        C["pre"]=light(R,"pre")
        for a in("n1","n2","trap","cabin"): C[a]=cen("BuildingHealth",*T.plots[a],T.width[a]/2+3)[1]
        d=dict(f=str(S.f),spot=ab.SPOT,C=C); d.update({k:getattr(T,k) for k in("plots","width","gate","start","end","centre")}); save(d); print(C)
if sys.argv[1]=="go":
    d=pickle.load(open(PK,"rb")); S,T,R=mk(d); C=d["C"]; GAP=float(sys.argv[2]); R.begin(); W=T.width; ev={}
    put(R,"first","Fire"); C["first"]=light(R,"first"); r=lambda a:max(8,W[a]/2+4)
    x0=(T.plots["pre"][0]+T.plots["first"][0])/2; z0=(T.plots["pre"][1]+T.plots["first"][1])/2; big=max(max(abs(p[0]-x0),abs(p[2]-z0)) for a,p in C.items() if a not in("trap","cabin"))+8
    R.do(probe("Stand",x0,z0-4,0),"wait 2","capture t54c","waitidle 30","wait .5"); print("  middle",x0,z0,"reach %.0f"%big)
    s=dens(R,"brk",x0,z0,big,nearest("BuildingHealth",C["pre"],3)+nearest("BuildingHealth",C["first"],3),24); t0=s[0][0]-.05; T0=time.time()
    if GAP>30:
        x,z=T.plots["trap"]; R.do(probe("Stand",x,z-W["trap"]/2-3,0),"wait .7"); h=near("trapTrigger",x,z,r("trap")); ev["spring"]=("trap",dens(R,"spring",x,z,r("trap"),["call %s trapTrigger.SprungTrap"%h[0][0]],24))
        q=R.do("type ResetTraps 100 all")[0].lines; hs=[m.group(1) for l in q for m in [re.search(r"(#-?\d+)",l)] if m]; best=None
        for g_ in hs:
            v=R.do("get %s Transform.position"%g_,quiet=True)[0]
            if v.lines and not v.error:
                p=e2e.parse_vec(v.lines[0])
                if abs(p[0]-x)<r("trap") and abs(p[2]-z)<r("trap"): best=g_
        print("  ResetTraps",len(hs),best)
        if best: ev["reset"]=("trap",dens(R,"reset",x,z,r("trap"),["call %s ResetTraps.RestoreSafe"%best],24))
        x,z=T.plots["cabin"]; R.do(probe("Stand",x,z-W["cabin"]/2-3,0),"wait .7",probe("Use",x,z,W["cabin"]/2+3,R.f/"cab.log"),"wait .8",probe("Use",x,z,W["cabin"]/2+3,R.f/"cab.log"),"wait .8"); b=nearest("BuildingHealth",C["cabin"],5)[0].split()[1]
        ev["repair"]=("cabin",dens(R,"repair",x,z,r("cabin"),["call %s BuildingHealth.RespawnBuilding"%b],24)); R.do(probe("Stand",x0,z0-4,0))
    R.do("wait %.1f"%max(.1,GAP-(time.time()-T0)),timeout=GAP+30); a0=float(e2e.parse_value(R.do(T.clock())[0].lines[0]).split()[0])
    s2=dens(R,"ld",x0,z0,big,["restore t54c"],24); R.do("wait 1"); R.finish(); d.update(C=C,s=s,s2=s2,a0=a0,t0=t0,ev=ev,x0=x0,z0=z0,big=big); save(d); print("  broken %.2f, load asked %+.2f"%(t0,a0-t0))
if sys.argv[1]=="look":
    d=pickle.load(open(PK,"rb")); S,T,R=mk(d); C=d["C"]; t0,a0,x0,z0,big=[d[k] for k in("t0","a0","x0","z0","big")]; S.f=R.f
    if abs(float(G.get(P,R.c+".Duration"))-d["len"])>.1 if "len" in d else True: T.stop(); G.run("call %s %s._timer.SelectComparison Last"%(P,S.M),"wait .5","call %s %s.ToggleReplayCamera"%(P,S.M),"wait 3","set %s %s._camView FirstPerson"%(P,S.M))
    print("  replay of",G.get(P,R.c+".Duration"))
    ww={"pre":1.3,"first":1.3,"n2":4,"cabin":15}
    def show(tag,q):
        for a in ww: print("   %-7s %-6s"%(tag,a),"meshes",steps(q,C[a],ww[a],t0),"" if a in("n2","cabin") else "|| flames "+line(q,C[a],t0))
    show("run",d["s"]); show("run",d["s2"]); q=play(R,t0-.4,x0,z0,big,25,.0,"A",False); show("replay",q)
    J=sorted([t0+(a0-t0)*k/8. for k in range(2,8)]); o=[]
    for i,c in enumerate(J):
        f=R.f/("j%d.txt"%i); R.do("set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,c),"set %s %s._camSnap true"%(P,S.M),"wait .4",probe("Drawn",x0,z0,big,f)); o.append((c,ab.things(f.read_text(encoding="utf-8"))))
    show("between",o); q=play(R,a0-.3,x0,z0,big,60,.0,"B",False); print("  load asked at %+.2f, run seen back %+.2f"%(a0-t0,d["s2"][0][0]-t0)); show("replay",q)
    for n,(a,s) in d["ev"].items():
        x,z=T.plots[a]; r=max(8,T.width[a]/2+4); e0=s[0][0]-.05; q=play(R,e0-.4,x,z,r,45,.0,"E"+n,False); w=T.width[a]/2+1; print("==",n,"at %.2f"%e0); print("   run   ",steps(s,C[a],w,e0)); print("   replay",steps(q,C[a],w,e0))
    logs_=[l for l in open(r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace") if "Exception" in l]; print("exceptions in the log",len(logs_))

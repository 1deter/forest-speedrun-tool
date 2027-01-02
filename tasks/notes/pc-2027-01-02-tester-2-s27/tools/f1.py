exec(open(str(e2e.ROOT/"tasks/notes/pc-2027-01-02-tester-2-s25/tools/c0.py"),encoding="utf-8").read(),globals())
# T-1255 steps 1 to 7: one filmed run, the profiler on before it. What was read goes to s26-f1.json
import math, json, ctypes
m39=r.shared("39_water_birds_rides"); DV,RT_=g.mod("debugview"),g.mod("runtimer"); T_="static:ForestOverlay.Game.GameProfiler Table"
QF=ctypes.c_longlong(); ctypes.windll.kernel32.QueryPerformanceFrequency(ctypes.byref(QF)); MS=lambda k: 1000.0*k/QF.value
WHAT="overlay::FindGeese,overlay::SampleActors,overlay::Read,overlay::ReadSky,overlay::Membership,overlay::TryTake"
g.run("set %s %s._profilerExtraCfg.Value %s"%(e2e.PLUGIN,DV,WHAT),*(["call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV)] if g.get(e2e.PLUGIN,DV+"._profiler.Active")!="True" else []),"wait 4",errors_ok=True)
def rows():
    n=int(S.number(g.run("get %s._count"%T_)[0]) or 0); NM=[" ".join(v.lines).split("=",1)[-1].strip()[:80] for v in g.run(*["get %s._names[%d]"%(T_,i) for i in range(n)])]
    return NM
NM=rows(); MINE=[i for i,n in enumerate(NM) if re.search(r"FindGeese|SampleActors|::Read|\.Read|ReadSky|Membership|TryTake",n)]; show("rows",len(NM),"mine",len(MINE),[NM[i] for i in MINE][:40])
def tab():
    q=g.run(*["get %s.%s[%d]"%(T_,f,i) for i in MINE for f in ("_calls","_ticks","_maxTicks")]); o={}
    for k,i in enumerate(MINE):
        c_,t_,m_=[S.number(v) or 0 for v in q[3*k:3*k+3]]
        if c_: o[NM[i].strip('"').split("  (")[0]]=(int(c_),round(MS(t_)/c_,4),round(MS(m_),3))
    return o
def wins(n):
    w=[]
    for _ in range(n): g.run("call %s.Reset"%T_,"wait 7"); w.append((g.get(e2e.PLUGIN,RT_+"._actors.Following"),tab()))
    return w
def pl(h): return [float(v) for v in S.PLACE.search("\n".join(g.run("get %s Transform.position"%h)[0].lines)).groups()]
def yaw(p,q): return math.degrees(math.atan2(q[0]-p[0],q[2]-p[2]))%360
def look(p,q,pitch=None,w=0.3):
    d=math.hypot(q[0]-p[0],q[2]-p[2]); pt=math.degrees(math.atan2(p[1]+.7-q[1],d)) if pitch is None else pitch; g.run("tp %.2f %.2f %.2f %.0f"%(p[0],p[1],p[2],yaw(p,q)),*S.tilt(pt),"wait %g"%w)
def val(h,f): a=g.run("get %s %s"%(h,f),errors_ok=True)[0]; return a.error[:60] if a.error else " ".join(a.lines).split("=",1)[-1].strip()[:60]
F1={}
def pond(r_,out):
    P0=(m39.POND[0],m39.POND[1]+1.5,m39.POND[2]); g.run("tp %.1f %.1f %.1f 0"%P0,"wait 1"); r.until("fish", lambda: len(S.nearest(r,"Fish",40))>3, 20); f=S.nearest(r,"Fish",40); q=pl(f[0][0]); look(P0,(2*P0[0]-q[0],q[1],2*P0[2]-q[2]),0,5)
    F1["fish"]=[(h,[round(v,1) for v in p_],val(h,"Fish.animator.enabled")) for h,p_ in S.nearest(r,"Fish",40)][:8]; F1["me"]=me(); S.moment(r,out,"back")
    g.run("call %s.Reset"%T_,"set static:ForestOverlay.Game.ActorReader Last._gooseCtrls null","wait 1"); F1["geese"]=tab(); F1["t_turn"]=S.number(g.run(S.elapsed(r))[0])
    look(me(),q); g.run("wait 1"); F1["mesh"]=[(h,val(h,"GameObject.name"),val(h,"Fish.animator.enabled"),[val(h,"GameObject.GetComponentInChildren(SkinnedMeshRenderer).sharedMesh.name")]) for h,_ in S.nearest(r,"Fish",40)][:8]; S.moment(r,out,"fishes")
    F1["pond"]=wins(3)
def kill(r_,out):
    f=S.nearest(r,"Fish",40); h=f[0][0]; q=pl(h); look((q[0]-2.0,max(q[1]+1.6,m39.POND[1]+.6),q[2]),q); S.moment(r,out,"k0"); F1["kill"]=[h,pl(h),S.number(g.run(S.elapsed(r))[0])]; g.run("call %s Fish.Hit 100"%h,"wait 1",errors_ok=True); S.moment(r,out,"k1"); F1["kill"].append(val(h,"Transform.position")); g.run("wait 3.5"); S.moment(r,out,"k5"); F1["kill"].append(val(h,"Transform.position"))
def flock(r_,out):
    g.run("tp %.1f %.1f %.1f 0"%m39.GEESE,"wait 6"); near=S.nearest(r,"newGooseAi",100); p_=me(); F1["near"]=(len(near),sum(math.dist(a,p_)<38 for _,a in near)); S.moment(r,out,"flock"); F1["flock"]=wins(5); F1["near2"]=len([1 for _,a in S.nearest(r,"newGooseAi",100) if math.dist(a,me())<38]); g.run("call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),errors_ok=True)
def bird(r_,out):
    SH=(642.0,61.0,402.7); g.run("tp %.1f %.1f %.1f 90"%SH,*S.tilt(20),"wait 2"); p_=me(); b_=S.nearest(r,"lb_Bird",400); F1["birds"]=len(b_)
    if not b_: F1["bird"]="none within 400 m"; return
    h=b_[0][0]; g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,p_[0]+3,p_[1]-.9,p_[2]),"wait 0.9",errors_ok=True); F1["bird"]=[h,S.number(g.run(S.elapsed(r))[0]),val(h,"Transform.position"),val(h,"lb_Bird.flying")]; S.moment(r,out,"b0")
    g.run("call %s lb_Bird.Hit 5"%h,"wait 0.4",errors_ok=True); S.moment(r,out,"b1"); F1["bird"].append(val(h,"GameObject.activeInHierarchy")); g.run("wait 2.2"); S.moment(r,out,"b3")
OO=S.film(r,"e2e-s26-water",[(1.5,pond,None),(0,kill,None),(0,flock,None),(0,bird,None),(0,("wait 0.5",),"end")],state={"hands":True})
F1["at"]={k:v["t"] for k,v in OO["at"].items()}; json.dump(F1,open("C:/ForestCopies/s26-f1.json","w"),default=str)
show({k:v for k,v in F1.items() if k not in("pond","flock")}); show([l[:200] for l in OO["said"]])
for w in ("pond","flock"):
    for f_,t in F1[w]: show(w,"followed",f_,{k.split(".")[-1] if k.count(".")<2 else ".".join(k.split(".")[-2:]):v for k,v in t.items() if v[2]>=0.05 or re.search("SampleActors|ActorReader|TryTake|Member",k)})

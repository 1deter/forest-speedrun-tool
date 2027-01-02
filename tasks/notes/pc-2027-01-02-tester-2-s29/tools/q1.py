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
# T-2891 step 1: c1 of sitting 27 with its two changes: _met and _knownReach read, Spent before the first window and after each
SP="e2e-s29-lake"; b.clean(r); clock.make_state(r,SP,LAND,narrow=True,hands=True)
g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true","release all","tab close","select "+SP,"restart "+SP,timeout=300); r.until("first move", lambda: F.holding(g),15); g.run("wait 0.5","axis Vertical 1 0.3","wait 1")
NM=rows(); MINE=[i for i,n in enumerate(NM) if re.search(r"SampleActors|SceneWatch\.Read\"|ActorReader\.Read\"",n)]; show("rows",len(NM),[NM[i] for i in MINE])
SWW="static:ForestOverlay.Game.SceneWatch"
def spent(): a=g.run("call %s Spent"%SWW,errors_ok=True)[0]; return a.error or " ".join(a.lines)[-170:]
def win(tag,v=None,pre=()):
    if v: g.run("set %s _sweepNext %s"%(SWW,v),"wait 1.5")
    spent(); g.run("call %s.Reset"%T_,*(list(pre)+["wait 7"]),errors_ok=True,timeout=60); o=tab(); sp=spent()
    show(tag,"followed",g.get(e2e.PLUGIN,RT_+"._actors.Following"),{k.split(".")[-2].split("::")[-1]+"."+k.split(".")[-1] if "." in k else k:z for k,z in o.items()}); show("    met,reach,things,named",[S.value(a) for a in g.run(*["get %s %s"%(SWW,q) for q in("_met","_knownReach","Things.Count","Named.Count")])],sp)
g.run("tp 642 61 402.7 90","wait 3"); win("shore on"); win("shore off","999999"); win("shore on","0"); win("shore off","999999"); g.run("set %s _sweepNext 0"%SWW,"wait 1")
win("shore jump 200 m and back",None,["tp 842 90 402.7 90","wait 2","tp 642 61 402.7 90"])
g.run("tp %.1f %.1f %.1f 0"%(m39.POND[0],m39.POND[1]+1.5,m39.POND[2]),"wait 6"); win("pond on"); win("pond off","999999"); win("pond on","0")
show("recorder",g.get(e2e.PLUGIN,RT_+"._recorder.State") if 0 else S.value(g.run(S.elapsed(r))[0])); show(errs(0) if 0 else "")
g.run("call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),errors_ok=True); r.shot("q1-end"); show(me())

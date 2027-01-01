# T-1580, T-1585: gates of two leaves, old and new, one of one leaf right beside; a stick into a blueprint placed in the run
r.step="5b-5"; R36=r.shared("36_building_run"); BB.clean(r); P0={}; D_=R36.PLOTS[2]
def gate(x,z,two):
    """two leaves: the placed blueprint's far end moved out to 9 logs before it is finished"""
    was={q[1:] for q in ghosts()}
    g.run(BB.probe("Stand",x,z-4,0),"wait 0.5",BB.probe("Make","WallDefensiveGate"),"wait 0.5",BB.probe("Aim",x,z,2),"wait 0.2",BB.probe("Place"),BB.probe("Stand",x,z-9,0),"wait 1.1",errors_ok=True,timeout=60)
    h,n,gx,gz=[q for q in ghosts() if q[1:] not in was][0]; k="WallDefensiveGateArchitect"
    if two:
        t_=(h,S.nearest(r,k,60)); h2=sorted(t_[1],key=lambda q:e2e.dist((q[1][0],0,q[1][2]),(gx,0,gz)))[0][0]; h=h2
        a=[e2e.parse_value(q.lines[0]) for q in g.run(*["get %s %s.%s"%(h,k,f) for f in ("_p1","_p2","_logWidth")],errors_ok=True)]; p1,p2,w_=e2e.parse_vec(a[0]),e2e.parse_vec(a[1]),float(a[2]); d=e2e.dist(p1,p2)
        q2=[p1[i]+(p2[i]-p1[i])*w_*9/d for i in range(3)]; g.run("set %s %s._p2 %.3f,%.3f,%.3f"%((h,k)+tuple(q2)))
    g.run(BB.probe("Build",gx,gz,2),"wait 2",errors_ok=True,timeout=60)
    hs=[q for q in BB.of(r,"WallDefensiveGate",gx,gz,12) if q[0] not in P0.values()]; o=hs[0]; P0[o[1]]=o[0]
    show("gate two leaves wanted",two,"at",o[1],"_target2:",g.run("get %s WallDefensiveGate._target2"%o[0],errors_ok=True)[0].lines[0][:90]); return o[1][0],o[1][2]
# the game builds a gate OPEN: shut first. T-1580 each way with two leaves; T-1582: left shut, WATCH, back to 0, ESC
W2={}
def ready(r): W2["old"]=gate(636,-711,True); return M.to_start(r)
def turn(n,shut): return lambda r,out:(R36.turn(W2["old"],n,shut)(r,out))
def logs_(f): return sorted((round(t.p[0],1),round(t.p[2],1)) for t in BB.ALL.things((r.folder/(f+".txt")).read_text(encoding="utf-8")) if t.mesh=="LogMid_Spike")
far=lambda a,b_: len(set(a)^set(b_))
acts=[(1.5,lambda r,out:g.run(BB.ALL.probe("Stand",648,-700,270),"wait 1.2"),None),(0,lambda r,out:BB.seen("g-open",*W2["old"],9)(r,out),None),(0,turn("g-shut",True),None),(0,turn("g-open2",False),None),(0,turn("g-shut2",True),None),(0,("wait 0.5",),"end")]
out=S.film(r,"e2e-5b-leaves",acts,state={"hands":True,"prepare":ready}); N=("g-open","g-shut","g-open2","g-shut2")
show("logs moved in the run",[far(logs_("run-"+a_),logs_("run-"+b_)) for a_,b_ in zip(N,N[1:])]); BB.drawn(r,"live-1",*W2["old"],9)
mk=S.show(r,"e2e-5b-leaves"); BB.same(r,out,N,"a two-leaf gate shut, opened, shut",only=BB.part); S.beside(r,out,N,"both leaves, every log",crop=None)
g.run(*S.stand(r,0.05)); BB.drawn(r,"zero-1",*W2["old"],9); show("at 0 s against the run's open gate: logs elsewhere",far(logs_("zero-1"),logs_("run-g-open")))
S.over(r,mk); BB.drawn(r,"live-2",*W2["old"],9); show("after ESC against before WATCH",far(logs_("live-1"),logs_("live-2")),"against the run's end",far(logs_("live-2"),logs_("run-g-shut2")))

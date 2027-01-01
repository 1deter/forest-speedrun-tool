# T-1580, T-1585: gates of two leaves, old and new, one of one leaf right beside; a stick into a blueprint placed in the run
r.step="5b-1"; R36=r.shared("36_building_run"); BB.clean(r); P0={}; D_=R36.PLOTS[2]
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
W2={}
def ready(r):
    W2["old"]=gate(636,-711,True); W2["next"]=gate(639.5,-711,False); return M.to_start(r)
def new(r,out):
    g.run(*BB.look_at(654,-707,back=9)); BB.seen("new-empty",654,-707,9,picture=False)(r,out); W2["new"]=gate(654,-711,True); BB.seen("new-built",*W2["new"],9)(r,out)
def turn(k,n,shut): return lambda r,out: (R36.turn(W2[k],n,shut)(r,out))
def stick(r,out):
    g.run(*BB.look_at(*D_,back=9)); BB.put(r,"LeafShelter",*D_,back=5,finish=False); g.run("wait 1"); R36.sticks(D_,"hut-stick")(r,out); BB.seen("hut-stick",*D_,7)(r,out)
acts=[(1.5,lambda r,out:g.run(*BB.look_at(*W2["old"],back=8)),None),(0,lambda r,out:BB.seen("old-shut",*W2["old"],9)(r,out),None),(0,turn("old","old-open",False),None),(0,turn("next","next-open",False),None),(0,turn("old","old-shut2",True),None),(0,turn("next","next-shut",True),None),
 (0,new,None),(0,turn("new","new-open",False),None),(0,turn("new","new-shut",True),None),(0,stick,None),(0,("wait 0.5",),"end")]
out=S.film(r,"e2e-5b-gates",acts,state={"hands":True,"prepare":ready}); show("turned",out.get("turned"),"put",out.get("put"))
for a_,b_2 in (("old-shut","old-open"),("old-open","next-open"),("next-open","old-shut2"),("old-shut2","next-shut"),("new-built","new-open"),("new-open","new-shut")): show(a_,"->",b_2,"changed",BB.changed(r,a_,b_2))
mk=S.show(r,"e2e-5b-gates"); n=("old-shut","old-open","next-open","old-shut2","next-shut"); BB.same(r,out,n,"two gates of before the run, one with two leaves"); BB.same(r,out,("new-empty","new-built","new-open","new-shut"),"a gate of two leaves built in the run"); BB.same(r,out,("hut-stick",),"a blueprint with sticks in it")
S.beside(r,out,("old-open","next-open","new-open","hut-stick"),"leaves, outer logs, the stick's colour",crop=None); S.over(r,mk)

# T-1226 3: sticks round trees at a spot with a start state
ST=lambda t: [q for q in (t or []) if "Stick_" in q[0]]
home=R31.PLAIN; b1=None; g.run("restart "+SD,"wait 2","axis Vertical 1 0.2","wait 12",timeout=200)
b0=R31.settled(r,40); show("before the take",len(b0),"sticks",ST(b0)[:8],"all kinds",sorted({q[0] for q in b0})[:12]); key=None
for h_,p_ in S.nearest(r,"PickUp",40,"Stick")[:5]:
    g.run(*S.before_it(p_,1,60),"wait 1.5","call %s PickUp.GrabEnter"%h_,"wait 0.3","hold Take 1.2","wait 1.6",errors_ok=True); g.run(R31.at(home),"wait 4")
    b1=R31.settled(r,40)
    if b1 is not None and not R31.back(p_,b1): key=p_; break
show("taken",key,"left",len(b1 or []),"sticks",len(ST(b1)))
mk=S.show(r,SD); S.view(r,"FirstPerson"); g.run(*S.stand(r,oS["at"]["far"]["t"])); g.run("wait 2"); x.leave(r); g.run("wait 5"); b2=R31.settled(r,45)
show("5 s after ESC: taken one back",R31.back(key,b2),"missing",R31.gone(b1,b2),"sticks missing",[q for q in ST(b1) if not R31.back(q[1],b2)],"holding",F.holding(g),"at",x.here(r)); show(errs(mk),[l[-140:] for l in r.said(mk).splitlines() if "far views" in l])

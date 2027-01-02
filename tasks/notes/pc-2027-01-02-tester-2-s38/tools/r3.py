# no run: crouched, the jump's stroke down; then the calls a stronger hit has
def pos(): q=[z for z in rafts() if e2e.dist(z[1],SEA)<30]; return q[0] if q else (None,None)
g.run("tp %.0f %.0f %.0f 0"%SEA,"wait 1.5"); show(rafts()); h,p=pos(); hh=b.of(r,"BuildingHealth",p[0],p[2],8)[0][0]; hp=lambda: S.number(g.run("get %s BuildingHealth.Hp"%hh,errors_ok=True)[0]); b.drawn(r,"run-u0",p[0],p[2],7)
q=[float(v) for v in S.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position"%h)[0].lines)).groups()]; g.run("tp %.2f %.2f %.2f 0"%(q[0],q[1]+1.6,q[2]),"wait 1",*S.tilt(80))
g.run("press Jump","wait .25","press Fire1","wait 2",errors_ok=True); show("jump stroke",hp())
g.run("hold Crouch 3","wait 1","press Fire1","wait 1.3",errors_ok=True); show("crouched",hp()); g.run("wait 1")
b.drawn(r,"run-u1",p[0],p[2],7); show("changed",b.changed(r,"u0","u1"))
for i in range(6): g.run(P_("Use",p[0],p[2],7,r.folder/"raft-use.log"),"wait .5",errors_ok=True)
b.drawn(r,"run-u2",p[0],p[2],7); show("six script hits",hp(),"changed",b.changed(r,"u1","u2")); r.shot("r3"); Image.open(r.folder/"r3.png").convert("RGB").resize((800,450)).save("C:/ForestCopies/s38-r3.jpg")

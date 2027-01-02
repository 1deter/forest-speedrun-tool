# T-2889 4 from the chair, really sitting; then the chair after a load: E, step away, come back, E
exec(open(str(e2e.ROOT/"tasks/notes/pc-2027-01-02-tester-2-s25/tools/c0.py"),encoding="utf-8").read(),globals())
e2e.segments(r.context(),F.spot("e2e-s25-go",660.0,LAND[1]+.1,-690.0)); g.run("wait 0.5"); b.clean(r); e=b.put(r,"Chair",636,-709,back=6); show(e or "built")
B_=lambda: S.nearest(r,"activateBench",80)[0]
def st_(t):
    h_=B_()[0]; q=g.run("get %s activateBench.Sitting"%h_,"get %s activateBench.enabled"%h_,"get %s AnimControl.sitting"%LP,errors_ok=True); show(t,dict(zip(("bench says sitting","bench on","he sits"),[v.error or S.value(v).split()[0] for v in q])))
def come(d=2.2):
    at=B_()[1]; g.run("tp %.2f %.2f %.2f 180"%(at[0],at[1]+.5,at[2]+6),"wait 0.8","tp %.2f %.2f %.2f 180"%(at[0],at[1]+.5,at[2]+d),*S.tilt(25),"wait 1.2")
T_=lambda: g.run("press Take","wait 2")
g.run("call %s Inventory.Equip 80 false"%LP,"wait 1.5"); clock.make_state(r,"e2e-s25-chair4",(650.0,LAND[1],-700.0),hands=True,start="manual")
come(); T_(); fr_("sits"); r.shot("g1"); mk=r.mark(); g.run("go e2e-s25-go","wait 0.1",errors_ok=True); fr_("Go from the chair"); g.run("wait 0.8"); fr_("0.9 s on"); walk(); r.shot("g2"); show([l[21:200] for l in r.said(mk).splitlines() if "Teleport" in l],errs(mk)[:3])
g.run("restart e2e-s25-chair4","wait 1",timeout=300); st_("RESTART, standing")
come(); T_(); st_("Take 1"); T_(); st_("Take 2"); come(); T_(); st_("went 6 m off, came back, Take")
g.run("restart e2e-s25-chair4","wait 1",timeout=300); st_("RESTART while sitting"); come(); g.run("axis Vertical 1 0.1","wait 0.5"); st_("came"); T_(); st_("Take 1"); come(); T_(); st_("off and back, Take"); T_(); st_("Take: up"); fr_("end")
sheet("go",["g1","g2"],2,".png"); i=Image.open(r.folder/"go.jpg"); i.resize((1000,int(i.height*1000/i.width))).save("C:/ForestCopies/s25-go.jpg",quality=85)

# T-2889-readings 1: every field of the chair's own script, before sitting, seated, after a Quick load, back at it, E, stepped away and back
exec(open(str(e2e.ROOT/"tasks/notes/pc-2027-01-02-tester-2-s25/tools/c0.py"),encoding="utf-8").read(),globals())
b.clean(r); e=b.put(r,"Chair",636,-709,back=6); show(e or "built")
B_=lambda: S.nearest(r,"activateBench",80)[0]
FL=["Sitting","enabled","Player","occupied1","occupied2","resetOccupied1","resetOccupied2","MyPickUp.activeSelf","Sheen.activeSelf"]
def st_(t):
    h_=B_()[0]; q=g.run(*["get %s activateBench.%s"%(h_,f) for f in FL],"get %s AnimControl.sitting"%LP,"get %s FpCharacter.Sitting"%LP,errors_ok=True)
    o={n:(v.error or S.value(v)).split()[0][:14] for n,v in zip(FL+["he sits","fpc.Sitting"],q)}
    show(t,h_," ".join("%s=%s"%(k.replace(".activeSelf",""),"T" if v=="True" else "F" if v=="False" else v) for k,v in o.items()))
def come(d=2.2):
    at=B_()[1]; g.run("tp %.2f %.2f %.2f 180"%(at[0],at[1]+.5,at[2]+6),"wait 0.8","tp %.2f %.2f %.2f 180"%(at[0],at[1]+.5,at[2]+d),*S.tilt(25),"wait 1.2")
T_=lambda: g.run("press Take","wait 2")
# no load: up by E, E again on the spot
come(); st_("before"); T_(); st_("seated"); T_(); st_("E: up"); T_(); st_("E on the spot"); T_(); st_("E on the spot 2"); come(); T_(); st_("away, back, E"); T_(); st_("E: up")
# up by the bridge, no load
come(); T_(); st_("seated"); g.run("call %s SpecialActions.SendMessage UpFromBench"%LP,"wait 1",errors_ok=True); st_("UpFromBench by the bridge"); r.shot("upb"); T_(); st_("E 1"); T_(); st_("E 2"); come(); T_(); st_("away, back, E"); T_(); st_("E")

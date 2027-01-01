R2=P.load_file(e2e.ROOT/"tests"/"rounds"/"02_clean_run.py","r2h"); B=r.shared("buildings"); R36=r.shared("36_building_run"); k=r.mark(); Gt=(636,-711); el=lambda: round(R2.elapsed(r),2); T={}
g.run(B.probe("Stand",Gt[0],Gt[1]-9,0),"wait 3"); b("player")
show("gate",B.put(r,"WallDefensiveGate",*Gt,back=9),el()); g.run("wait 1"); pic("11-gate-shut"); f=B.of(r,"WallDefensiveGate",*Gt,9); show("found",f); T["shut"]=el()
def turn(shut,name):
    h=f[0][0]; G_="WallDefensiveGate"; T[name+"-from"]=el()
    o=g.run("call %s %s.ToggleDoorStatusAction %s"%(h,G_,str(shut).lower()),"set %s %s._alpha 0"%(h,G_),"set %s %s._currentAction %s"%(h,G_,"Closing" if shut else "Openning"),"set %s %s.enabled true"%(h,G_),"wait 3",errors_ok=True); show(name,[a.error for a in o if a.error]); T[name]=el(); pic("11-"+name)
if f: turn(False,"gate-open"); turn(True,"gate-shut2"); turn(False,"gate-open2")
for kind,at in (("Wall",(612,-711)),("Floor",(590,-690)),("Stairs",(560,-640))):
    show(kind,B.put(r,kind,*at,back=9),el()); g.run("wait 1"); T[kind]=el(); pic("11-"+kind)
show("T",T); show([l.split("] ",1)[-1][:190] for l in r.said(k).splitlines() if "Replay" in l and "Bridge" not in l],errs(k))

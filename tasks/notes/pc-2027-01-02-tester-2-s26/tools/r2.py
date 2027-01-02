# the thrower: Quick load, RESTART, Go at the seat, no rock; its exit by the bridge first
OUT="call %s SpecialActions.SendMessage exitThrower"%LP
def one(t,*l,**k):
    sit() if not k.get("early") else (sit_early()); ts(t+" | seated"); mk=r.mark(); z=g.run(*l,timeout=300,errors_ok=True); ts("  after"); show("  ",[v.error for v in z if v.error],errs(mk)[:3])
    on=g.run("get %s AnimControl.onRockThrower"%LP)[0].lines[0]
    if "True" in on: g.run("press Take","wait 1.2"); ts("  then Take")
    g.run("wait 0.5"); walk("  walks")
def sit_early(): g.run("tp %.2f %.2f %.2f 0"%(AP[0],AP[1]+.8,AP[2]-5),"wait 0.6","tp %.2f %.2f %.2f 0"%(AP[0],AP[1]+.8,AP[2]-1.2),"wait 0.8","call %s activateRockThrower.GrabEnter 0"%A0,"press Take","wait 0.3",errors_ok=True)
one("Quick load","restore e2e-s26-th","wait 1"); one("RESTART","restart e2e-s26-thr","wait 1"); one("Go","go e2e-s26-go","wait 1")
one("exit, then Quick load",OUT,"restore e2e-s26-th","wait 1.3"); one("exit, then RESTART",OUT,"restart e2e-s26-thr","wait 1.3"); one("exit, then Go",OUT,"go e2e-s26-go","wait 1.3")
one("0.3 s after Take: exit, then RESTART",OUT,"restart e2e-s26-thr","wait 1.3",early=True)
sit(); ts("used again"); g.run("press Take","wait 1.3"); ts("let go by Take")

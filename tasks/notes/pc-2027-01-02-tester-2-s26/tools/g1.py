# the coordinator's names, live: what says the player is held, before, held, after an ordinary E (the crane and the thrower of the states of start 1)
exec(open(str(e2e.ROOT/"tasks/notes/pc-2027-01-02-tester-2-s25/tools/c0.py"),encoding="utf-8").read(),globals())
SA="%s SpecialActions.GetComponent"%LP
def rd(t,c_,f): show(t,{k.split(").")[-1].replace("AnimControl.","Anim."):(v.error or " ".join(v.lines).split("=",1)[-1]).strip()[:34] for k,v in zip(f,g.run(*["get "+(k if " " in k else c_+" "+k) for k in f],errors_ok=True))})
g.run("restore e2e-s26-crane","wait 2",timeout=240); c=S.nearest(r,"CraneTrigger",60)[0][0]
FC=[SA+"(playerCraneClimbAction)._onCrane",SA+"(playerCraneClimbAction)._triggerTr","CraneTrigger._state","static:Grabber Filter"]
p_=[float(v) for v in S.PLACE.search("\n".join(g.run("get %s CraneTrigger.transform.position"%c)[0].lines)).groups()]
rd("crane, never used",c,FC); g.run("tp %.2f %.2f %.2f 0"%(p_[0],p_[1]+1.4,p_[2]-1.1),"wait 1","set %s CraneTrigger._floor.enabled true"%c,"call %s CraneTrigger.GrabEnter"%c,"press Take","wait 0.1",errors_ok=True); rd("0.1 s after E",c,FC); g.run("wait 1","press Take","wait 0.5"); rd("E again",c,FC)
g.run("restore e2e-s26-th","wait 2",timeout=240); A0,AP=S.nearest(r,"activateRockThrower",60)[0]
FT_=[SA+"(playerEnterRockThrowerAction).currentThrowerGo",SA+"(playerEnterRockThrowerAction).currentTriggerGo","%s AnimControl.onRockThrower"%LP,"activateRockThrower.activated","%s AnimControl.onRope"%LP]
rd("thrower, never used",A0,FT_); g.run("tp %.2f %.2f %.2f 0"%(AP[0],AP[1]+.8,AP[2]-5),"wait 0.6","tp %.2f %.2f %.2f 0"%(AP[0],AP[1]+.8,AP[2]-1.2),"wait 0.8","call %s activateRockThrower.GrabEnter 0"%A0,"press Take","wait 0.05",errors_ok=True); rd("0.05 s after E",A0,FT_); g.run("wait 3"); rd("seated",A0,FT_); g.run("press Take","wait 1.3"); rd("E again",A0,FT_)
g.run("restore e2e-s26-chair","wait 2",timeout=240); h_,at=S.nearest(r,"activateBench",80)[0]
FB=[SA+"(PlayerSitAction).currentChair","activateBench.Sitting","%s AnimControl.sitting"%LP]; rd("chair %s, before"%h_,h_,FB)
g.run("tp %.2f %.2f %.2f 180"%(at[0],at[1]+.5,at[2]+6),"wait 0.8","tp %.2f %.2f %.2f 180"%(at[0],at[1]+.5,at[2]+2.2),*S.tilt(25),"wait 1.2"); g.run("press Take","wait 1.5"); rd("sits",h_,FB); show("its chair",g.run("get %s(PlayerSitAction).currentChair.GetComponent(activateBench)"%SA,errors_ok=True)[0].lines); g.run("press Take","wait 1"); rd("up by E",h_,FB)

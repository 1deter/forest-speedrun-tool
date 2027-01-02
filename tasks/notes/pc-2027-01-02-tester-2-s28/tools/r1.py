# step 2: the rock thrower's seat: RESTART, Quick load, Go, 0.3 s after E, with a rock in it, and to the state without it
b.clean(r); e=b.put(r,"RockThrower",640,-712,back=8); show(e or "built")
g.run("tp 655 %.2f -700 270"%(LAND[1]+.2),"wait 1.2"); g.run("capture e2e-s28-th",timeout=240); g.run("wait 0.5"); clock.make_state(r,"e2e-s28-thr",(655.0,LAND[1],-700.0),hands=True,start="manual")
def ts(t):
    q=g.run("get %s AnimControl.onRockThrower"%LP,"get %s Rigidbody.isKinematic"%LP,"get %s FpCharacter.enabled"%LP,"get %s AnimControl.lockGravity"%LP,"get %s Inventory.RightHand._itemId"%LP,"get %s Create.Grabber.gameObject.activeSelf"%LP,errors_ok=True)
    show(t,me(),dict(zip(("on","kin","fpc","lockG","hand","grabber"),[(v.error or " ".join(v.lines).split("=",1)[-1]).strip()[:20].replace("(Boolean)","") for v in q])))
def sit(w=3.5):
    A0,AP=S.nearest(r,"activateRockThrower",90)[0]; g.run("tp %.2f %.2f %.2f 0"%(AP[0],AP[1]+.8,AP[2]-5),"wait 0.6","tp %.2f %.2f %.2f 0"%(AP[0],AP[1]+.8,AP[2]-1.2),"wait 0.8","call %s activateRockThrower.GrabEnter 0"%A0,"press Take","wait %g"%w,errors_ok=True)
def one(t,*l,**k):
    sit(k.get("w",3.5)); ts(t+" | seated"); mk=r.mark(); z=g.run(*l,timeout=300,errors_ok=True); ts("   after"); show("  ",[v.error for v in z if v.error],errs(mk)[:3],tells(mk)); walk(); r.shot("h-"+t.replace(" ","")); ts("   after the walk")
one("RESTART","restart e2e-s28-thr","wait 1"); one("Quick load","restore e2e-s28-th","wait 1"); one("Go","go e2e-s28-go","wait 1"); one("RESTART early","restart e2e-s28-thr","wait 1",w=0.3)
sit(); ts("used again"); g.run("press Take","wait 1.3"); ts("let go by E")
HO=S.nearest(r,"MultiThrowerItemHolder",90)[0]; ho=HO[0]; tp=HO[1]; ROCK=53
def ld(t): show(t,"items",[S.value(a) for a in g.run(*["get %s MultiThrowerItemHolder._items[%d]"%(ho,i) for i in range(3)],errors_ok=True)])
g.run("tp %.2f %.2f %.2f 180"%(tp[0],LAND[1]+.3,tp[2]+1.2),"wait 0.6"); g.run(S.add(ROCK,2),S.equip(ROCK),"wait 1.2","call %s MultiThrowerItemHolder.GrabEnter"%ho,"set %s MultiThrowerItemHolder._currentAddItem 32"%ho,"wait 0.2","press Craft","wait 0.5","call %s MultiThrowerItemHolder.GrabExit"%ho,errors_ok=True); ld("loaded"); g.run(*S.STASH); g.run("wait 0.6")
one("RESTART rock","restart e2e-s28-thr","wait 1"); ld("  ")
sit(); ts("seated"); mk=r.mark(); g.run("restart "+CLEAN,"wait 2.5",timeout=300,errors_ok=True); ts("RESTART, no thrower there"); show(tells(mk),"left",len(S.nearest(r,"activateRockThrower",90) or [])); walk(); show("exceptions",[l[:200] for l in r.said(mk).splitlines() if "Exception" in l][:5])
sheet("h",["h-RESTART","h-Quickload","h-Go","h-RESTARTearly","h-RESTARTrock"],3,".png"); i=Image.open(r.folder/"h.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s28-h.jpg")

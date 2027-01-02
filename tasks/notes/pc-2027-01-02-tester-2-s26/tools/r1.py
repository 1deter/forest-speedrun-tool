# readings 3: a rock thrower built and finished, the seat empty of rocks: Take, Take off; Quick load, RESTART, Go at the seat; its exit first
b.clean(r); e=b.put(r,"RockThrower",640,-712,back=8); show(e or "built"); AT=S.nearest(r,"activateRockThrower",60); show(AT); A0=AT[0][0]; AP=AT[0][1]
g.run("tp 655 %.2f -700 270"%(LAND[1]+.2),"wait 1.2"); g.run("capture e2e-s26-th",timeout=240); g.run("wait 0.5")
clock.make_state(r,"e2e-s26-thr",(655.0,LAND[1],-700.0),hands=True,start="manual")
RTH="%s SpecialActions.GetComponent(playerEnterRockThrowerAction)"%LP
def ts(t):
    a=S.nearest(r,"activateRockThrower",60); q=g.run("get %s AnimControl.onRockThrower"%LP,"get %s Rigidbody.isKinematic"%LP,"get %s FpCharacter.enabled"%LP,"get %s AnimControl.lockGravity"%LP,"get %s Inventory.RightHand._itemId"%LP,"get %s activateRockThrower.enabled"%A0,"get %s GameObject.activeSelf"%A0,"get %s Create.Grabber.gameObject.activeSelf"%LP,"get %s Transform.parent"%LP,errors_ok=True)
    show(t,me(),dict(zip(("on","kin","fpc","lockG","hand","trig.on","trig.active","grabber","parent"),[(v.error or " ".join(v.lines).split("=",1)[-1]).strip()[:20].replace("(Boolean)","") for v in q])))
def sit(): g.run("tp %.2f %.2f %.2f 0"%(AP[0],AP[1]+.8,AP[2]-5),"wait 0.6","tp %.2f %.2f %.2f 0"%(AP[0],AP[1]+.8,AP[2]-1.2),"wait 0.8","call %s activateRockThrower.GrabEnter 0"%A0,"press Take","wait 3.5",errors_ok=True)
ts("before"); sit(); ts("seat"); r.shot("h1"); g.run("press Take","wait 1.5"); ts("Take off"); walk()
small("h1"); import shutil; shutil.copy("C:/ForestCopies/s25-h1.jpg","C:/ForestCopies/s26-h1.jpg")

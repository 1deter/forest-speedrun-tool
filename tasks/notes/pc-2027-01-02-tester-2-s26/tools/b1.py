# readings 2: a crane put up; its places and triggers
b.clean(r); e=b.put(r,"Crane",640,-712,back=8); show(e or "built"); g.run("wait 1")
CT=S.nearest(r,"CraneTrigger",60); show(CT,"me",me())
for h,_ in CT: show(h,[(v.error or " ".join(v.lines).split("=",1)[-1])[:60] for v in g.run(*["get %s CraneTrigger.%s"%(h,f) for f in ("transform.name","transform.position","_state","enabled","_mainTrigger","_driveOnPlatform","_platformTr.position","_maxHeight","_floor.enabled")],errors_ok=True)])
r.shot("cr"); small("cr"); import shutil; shutil.copy("C:/ForestCopies/s25-cr.jpg","C:/ForestCopies/s26-cr.jpg")

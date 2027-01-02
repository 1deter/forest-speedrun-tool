# step 10: the crane with its platform 6 m up, ridden; RESTART from there; then a WATCH begun at the crane, left with ESC's own way
b.clean(r); e=b.put(r,"Crane",640,-712,back=8); show(e or "built"); gh=[q for q in ghosts() if "Crane" in q[1]]
if gh: g.run(b.ALL.probe("Build",gh[0][2],gh[0][3],6),"wait 3",errors_ok=True,timeout=60)
c=S.nearest(r,"CraneTrigger",60)[0][0]; g.run("call %s CraneTrigger._platformTr.Translate 0 %.2f 0"%(c,97.9-44.54),"wait 1",errors_ok=True)
onit(); g.run("tp 650 %.2f -700 270"%(LAND[1]+.2),"wait 1"); clock.make_state(r,"e2e-s28-cr2",(650.0,LAND[1],-700.0),hands=True,start="manual"); c=S.nearest(r,"CraneTrigger",60)[0][0]
show("limits",[ " ".join(v.lines)[-60:] or v.error for v in g.run(*["get %s CraneTrigger.%s"%(c,f) for f in ("_maxHeight","_minHeight","_platformTr.localPosition","_speed")],errors_ok=True)])
g.run("call %s CraneTrigger._platformTr.Translate 0 6 0"%c,"wait 0.5",errors_ok=True); onit(); T_(); cs("on it, 6 m up")
for d in (-1,1,-1):
    g.run("axis Vertical %d 2"%d,"wait 2.1"); cs("Vertical %d, 2 s"%d)
r.shot("w0"); mk=r.mark(); g.run("restart e2e-s28-cr2","wait 1",timeout=300,errors_ok=True); fr_("RESTART"); show(errs(mk)[:3],tells(mk)); walk()

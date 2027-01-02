# RESTART while ridden down some metres (0.35 s), then a WATCH begun at the crane; he comes with the floor already on
def on2():
    global c
    c=S.nearest(r,"CraneTrigger",90)[0][0]; g.run("set %s CraneTrigger._floor.enabled true"%c,"wait 0.4",errors_ok=True); onit(); T_()
g.run("call %s CraneTrigger._platformTr.Translate 0 8 0"%c,"wait 0.5",errors_ok=True); on2(); cs("on it, 8 m up")
mk=r.mark(); q=g.run("axis Vertical -1 0.5","wait 0.3","get %s CraneTrigger._state"%c,"get %s CraneTrigger._platformTr.position.y"%c,"restart e2e-s28-cr2","wait 1",timeout=300,errors_ok=True); show("while ridden",q[2].lines,q[3].lines); fr_("RESTART"); show(errs(mk)[:3],tells(mk)); walk()
on2(); cs("on it"); mk=r.mark(); x.watch(r,"e2e-s28-go"); cs("in the replay"); r.shot("w1"); g.run("wait 1"); x.leave(r); cs("after the replay"); r.shot("w2"); walk("walks after it"); fr_("   then"); show(errs(mk)[:3],tells(mk))
g.run("wait 0.5"); on2(); cs("the crane again"); T_(); cs("let go")
sheet("w",["w1","w2"],2,".png"); i=Image.open(r.folder/"w.jpg"); i.resize((1000,int(i.height*1000/i.width))).save("C:/ForestCopies/s28-w.jpg")

# step 10: RESTART while ridden down some metres; WATCH begun at the crane, then left
c=S.nearest(r,"CraneTrigger",90)[0][0]; g.run("call %s CraneTrigger._platformTr.Translate 0 8 0"%c,"wait 0.5",errors_ok=True); onit(); T_(); cs("on it, 8 m up")
g.run("axis Vertical -1 0.8","wait 0.9"); cs("down 0.8 s"); r.shot("w0"); mk=r.mark(); g.run("restart e2e-s28-cr2","wait 1",timeout=300,errors_ok=True); fr_("RESTART"); show(errs(mk)[:3],tells(mk)); walk()
c=S.nearest(r,"CraneTrigger",90)[0][0]; onit(); T_(); cs("on it"); mk=r.mark(); x.watch(r,"e2e-s28-go"); cs("in the replay"); r.shot("w1"); g.run("wait 1"); x.leave(r); cs("after the replay"); r.shot("w2"); walk("walks after it"); fr_("   then"); show(errs(mk)[:3],tells(mk),x.ending(r,mk)[:4])
c=S.nearest(r,"CraneTrigger",90)[0][0]; onit(); T_(); cs("the crane again"); T_(); cs("let go")
sheet("w",["w0","w1","w2"],3,".png"); i=Image.open(r.folder/"w.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s28-w.jpg")

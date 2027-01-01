t0=time.time(); mk=r.mark(); tm=g.mod("runtimer")
g.run("tab close"); p.show(r,w17.MINE); g.run("tab close","wait 0.3"); show("own by spot, LOCAL open before",L.do(r,"spot "+six.FIVE,1,2)); K("3c",1); onpage("step 6b"); pic("i6"); K("3c",0.5)
r.option("edit.timer.decimals",3); r.option("edit.results.decimals",3)
was=r.g.get(e2e.PLUGIN,tm+".ReferenceKind"); show("kind",was)
# step 3: on without a finish
six.place(r,six.FIVE); g.run("axis Vertical 1 1.0","wait 0.5"); pic("i1"); g.run("wait 0.7"); pic("i2"); g.run("wait 1.5"); pic("i3"); g.run("wait 1.0"); pic("i4"); g.run("release all","wait 0.2")
g.run("call %s %s.SelectComparison Last"%(e2e.PLUGIN,tm),"wait 0.3",errors_ok=True); show("kind",r.g.get(e2e.PLUGIN,tm+".ReferenceKind"))
six.ride(r,six.FIVE,0.3); show("vs",res()); pic("i5"); closeres(); p.show(r,six.FIVE); show("page",table("i5w")[4:45]); g.run("tab close","call %s %s.SelectComparison %s"%(e2e.PLUGIN,tm,was),errors_ok=True)
show("errs",errs(mk),round(time.time()-t0))

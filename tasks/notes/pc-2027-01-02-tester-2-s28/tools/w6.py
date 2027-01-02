# WATCH of a run with a start state, begun at the crane; left: standing, free? the same at the thrower's seat is not played
out=S.film(r,"e2e-s28-wat",[(1.5,("axis Vertical 1 0.5","wait 0.6"),"walk")],state={"hands":True}); g.run("wait 1")
on2(); cs("on it"); mk=r.mark(); x.watch(r,"e2e-s28-wat"); cs("in the replay"); r.shot("w1"); g.run("wait 1"); x.leave(r); cs("after the replay"); r.shot("w2"); walk("walks after it"); fr_("   then"); show(errs(mk)[:3],tells(mk),x.ending(r,mk)[:3])
on2(); cs("the crane again"); T_(); cs("let go")
sheet("w",["w1","w2"],2,".png"); i=Image.open(r.folder/"w.jpg"); i.resize((1000,int(i.height*1000/i.width))).save("C:/ForestCopies/s28-w6.jpg")

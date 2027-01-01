F=x.first(r); beside(); g.run("wait 2"); r.shot("16-camp-again"); show(feet(),there("now"))
SID="e2e-t2855b"
g.run("select "+SID,"restart "+SID,"wait 1.5",timeout=120); show("held start",F.holding(g),feet()); m=r.mark(); g.run("restore t545b-away","wait 3",timeout=120); a=feet(); w=F.holding(g); g.run("wait 3"); b_=feet(); g.run("axis Vertical 1 0.4","wait 1.2","release all"); show("surface load from a held start: 3 s",a,"waits",w,"| 6 s",b_[2],"| after a step",feet(),short(m))

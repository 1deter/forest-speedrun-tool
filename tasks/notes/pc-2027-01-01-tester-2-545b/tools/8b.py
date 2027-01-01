F=x.first(r); show("waiting for the first move now:",F.holding(g))
g.run("release all","tp 640 95.25 -693 270","wait 2"); show("before",*feet(),"waits",F.holding(g))
for i in range(2):
    m=r.mark(); q=g.run("restore t545b-away","wait 3",timeout=120,errors_ok=True); show("surface on the surface",*feet(),"waits",F.holding(g),short(m))
SID="e2e-t2855b"
for t,l in (("quick-load","restart "+SID),("checkpoint","call %s %s.RestartFromCheckpoint 0"%(e2e.PLUGIN,g.mod("practicerun")))):
    home(); g.run("select "+SID); incave(); g.run(l,"wait 2",timeout=120); w=F.holding(g); a=feet(); g.run("axis Vertical 1 0.5","wait 1.5","release all"); show(t,a,"waits",w,"| after a step",feet())

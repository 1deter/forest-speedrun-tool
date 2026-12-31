A=s.known(r,"e2e-tao-w")["at"]; m=r.mark(); s.show(r,"e2e-tao-w"); g.run("wait 2")
for n in range(3):
    g.run(*jump(A["surface"]["t"]),"wait 3"); a=st(); g.run(*jump(A[("later","inside","later")[n]]["t"])); w=world(12); c=st(); show("jump into the cave",n,w,"whole",round(float(c["time"])-float(a["time"]),2),"behind",c["behind"],"scale",c["scale"]); r.shot("27-%d"%n)
show([lum("run-later"),lum("27-0"),lum("run-inside"),lum("27-1"),lum("27-2")]); r.shot("27-3"); show("still",diff("27-2","27-3"))
s.hold(r); g.run(*jump(A["surface"]["t"])); w=world(4); r.shot("27-surf"); show("back out",w,lum("run-surface"),lum("27-surf")); show(errs(m)); x.leave(r)

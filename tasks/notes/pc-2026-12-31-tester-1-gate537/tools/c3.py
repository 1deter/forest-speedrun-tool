m4=s.show(r,"e2e-fireF"); s.view(r,"FirstPerson")
for i,n in enumerate(("c1","c2","c3","c4","c1")):
    g.run(*s.stand(r,o4["at"][n]["t"])); pic("f-jump%d-%s"%(i,n)); show(n,"T",x.get(r,"_clock.T"),[(q[:60],q.split(";")[2:3]) for q in ps()])
for n in ("c1","c2","c3","c4"):
    s.played(r,o4["at"][n]["t"],2); pic("f-played-"+n)
x.leave(r); show("log",bad(m4)[-5:])

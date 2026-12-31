A=s.known(r,"e2e-tap-a")["at"]; m=s.show(r,"e2e-tap-a"); s.view(r,"FirstPerson"); show("watcher",d.here(r))
g.run(*s.stand(r,A["shut"]["t"]-0.1)); g.run("wait 2.5"); c=[a for a in cases() if e2e.dist(e2e.parse_vec(a[2]),(1052.95,48.63,522.05))<1.5]; show(c); root=c[0][0]; keep(ra=root)
r.shot("4-shut"); g.run(TOG)
for i in range(6):
    g.run("wait 0.6"); r.shot("4-play%d"%i); v=vals("get %s._clock.T"%RU); show("  play%d"%i,"T",v,parts(root)[0])
    if float(v[0])>A["one"]["t"]+1: break
g.run(TOG,"wait 0.5")
for n in ("all","shut","open"): g.run(*s.stand(r,A[n]["t"]-(0.1 if n=="shut" else 0))); g.run("wait 2"); r.shot("4-back-"+n); show(n,st()["T"],parts(root)[0])
show(shoved(m),errs(m)); show(rel(m,"Replay parts")[:4])

A=s.known(r,"e2e-tan-case3")["at"]; m=s.show(r,"e2e-tan-case3"); s.view(r,"FirstPerson")
g.run(*s.stand(r,A["dshut"]["t"]-0.3)); g.run("wait 2.5"); c,o=inst(keep()["b"]); near=min(o,key=lambda a:e2e.dist(e2e.parse_vec(a[1]),(1052.95,48.63,522.05))); root=near[0].split()[0]; show("the one",near,parts(root)[0])
r.shot("13-before"); g.run(TOG)
for i in range(6):
    g.run("wait 0.5"); r.shot("13-play%d"%i); v=vals("get %s._clock.T"%RU); show("  play%d"%i,"T",v,parts(root)[0]); 
    if float(v[0])>A["dall"]["t"]+1: break
g.run(TOG,"wait 0.5"); 
for n in ("dshut","dopen","done","dall","dflare"): g.run(*s.stand(r,A[n]["t"])); g.run("wait 1.5"); r.shot("13-"+n); show(n,st()["T"],parts(root)[0])
show([l[-300:] for l in r.said(m).splitlines() if "Replay world: the run" in l or "part" in l.lower() and "Replay" in l][:8],errs(m))

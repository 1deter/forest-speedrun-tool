t0=time.time(); g.run("tab close","wait 0.3"); mk=r.mark(); y=x.calm(r); f=x.first(r); at=(f.X,y,f.Z)
x.clock(r).make_state(r,"e2e-mg-quick",at,narrow=False); g.run("tp %.1f %.1f %.1f"%(f.X-17,y+0.5,f.Z),"wait 1"); m2=r.mark(); t=time.time(); g.run("select e2e-mg-quick","restart e2e-mg-quick","wait 0.5",timeout=200)
show("restart real s with 0.5 waited",round(time.time()-t,2),"metres from the spot",round(e2e.dist(e2e.parse_vec(g.get("player","Transform.position")),at),2)); pic("ql")
show([l[22:260] for l in r.said(m2).splitlines() if re.search("uick|restored|Restore|load",l) and "Bridge #" not in l][:10]); show("errs",errs(mk),round(time.time()-t0))

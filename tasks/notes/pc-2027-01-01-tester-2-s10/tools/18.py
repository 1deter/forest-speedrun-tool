t0=time.time(); y=x.calm(r); mk=r.mark(); g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z-2),"wait 1","capture e2e-s10-ql",timeout=100); g.run("tp %.2f %.2f %.2f 300"%(F.X+40,y+2,F.Z-20),"wait 1")
a=time.time(); g.run("restore e2e-s10-ql",timeout=100); show("bridge answered after",round(time.time()-a,2)); g.run("wait 1.5"); r.shot("ql"); b("get player Transform.position")
show([l[:260] for l in r.said(mk).splitlines() if re.search(r"uick load|restor|Restor|Load \d",l)][:10]); show("errs",errs(mk),round(time.time()-t0))

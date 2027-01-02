# job 2: an ordinary spot: RESTART and Quick load from 200 m off
b.clean(r); clock.make_state(r,"e2e-s28-plain",(650.0,LAND[1],-700.0),hands=True,start="manual"); g.run("capture e2e-s28-plainq",timeout=240); g.run("wait 1")
for t,l in (("RESTART","restart e2e-s28-plain"),("Quick","restore e2e-s28-plainq")):
    g.run("tp 760 %.2f -560 90"%(LAND[1]+12),"wait 1.5"); p=me(); mk=r.mark(); g.run(l,"wait 1",timeout=300,errors_ok=True); fr_(t+" from %s"%p); r.shot("n-"+t); walk(); show(errs(mk),[q[:200] for q in r.said(mk).splitlines() if "in place: done" in q])
sheet("n",["n-RESTART","n-Quick"],2,".png"); i=Image.open(r.folder/"n.jpg"); i.resize((1000,int(i.height*1000/i.width))).save("C:/ForestCopies/s28-n.jpg")

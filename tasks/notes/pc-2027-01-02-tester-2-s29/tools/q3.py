# job 2: an ordinary spot, RESTART and Quick load from far off (n1 of s28)
b.clean(r); clock.make_state(r,"e2e-s29-plain",(650.0,LAND[1],-700.0),hands=True,start="manual"); g.run("capture e2e-s29-plainq",timeout=240); g.run("wait 1")
for t,l in (("RESTART","restart e2e-s29-plain"),("Quick","restore e2e-s29-plainq")):
    g.run("tp 760 %.2f -560 90"%(LAND[1]+12),"wait 1.5"); p=me(); mk=r.mark(); g.run(l,"wait 1",timeout=300,errors_ok=True); fr_(t+" from %s"%p); r.shot("n-"+t); walk(); show(errs(mk),[q[:200] for q in r.said(mk).splitlines() if "in place: done" in q])
a=[Image.open(r.folder/("n-%s.png"%t)).convert("RGB").resize((700,394)) for t in("RESTART","Quick")]; o=Image.new("RGB",(1400,394)); [o.paste(i,(k*700,0)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s29-n.jpg",quality=85)
lg=e2e.CONFIG.parent/"LogOutput.log"; t=lg.read_text(encoding="utf-8",errors="replace").splitlines(); show("log",len(t),"errors",[l[:200] for l in t if "[Error" in l or "Exception" in l][:12],"plugin warnings",[l[:160] for l in t if "[Warning:ForestOverlay" in l][:8])

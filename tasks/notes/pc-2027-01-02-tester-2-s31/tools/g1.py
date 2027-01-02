clock=r.shared("05_clock_start")
b.clean(r); clock.make_state(r,"e2e-s31-plain",(650.0,LAND[1],-700.0),hands=True,start="manual"); g.run("capture e2e-s31-plainq",timeout=240); g.run("wait 1")
for t,l in (("RESTART","restart e2e-s31-plain"),("Quick","restore e2e-s31-plainq")):
    g.run("tp 760 %.2f -560 90"%(LAND[1]+12),"wait 1.5"); p=me(); mk=r.mark(); g.run(l,"wait 1",timeout=300,errors_ok=True); fr_(t+" from %s"%p); r.shot("n-"+t); walk(); show(errs(mk),[q[:200] for q in r.said(mk).splitlines() if "in place: done" in q])
a=[Image.open(r.folder/("n-%s.png"%t)).convert("RGB").resize((700,394)) for t in("RESTART","Quick")]; o=Image.new("RGB",(1400,394)); [o.paste(i,(k*700,0)) for k,i in enumerate(a)]; o.save("C:/ForestCopies/s31-n.jpg",quality=85)
# step 3 of T-2892: 40 s of a replay that plays, its view from a little above the runner: new roots, and pictures
S.show(r,S1); S.view(r,"ThirdPerson"); g.run(*S.stand(r,0.1)); RT=lambda:{}
pics=[]; seen={}; t1=time.time()
g.run("call %s._clock.TogglePause"%RC)
for i in range(4):
    for w_ in ("Feather_High","Blood","Splash"):
        for l in g.run("find %s"%w_,errors_ok=True)[0].lines:
            if "[inactive]" not in l and "#-" in l: seen.setdefault(re.search(r"#-\d+",l).group(0),(w_,i,l.strip()[:90]))
    n="g%d"%i; r.shot(n); pics.append(n); g.run("wait 1")
    S.hold(r); g.run(*S.stand(r,0.1+i*.8)); g.run("call %s._clock.TogglePause"%RC)
show("looked",round(time.time()-t1,1),"s",[v for v in seen.values()][:14]); x.leave(r); crop(pics,"g",(0,0,1,1))

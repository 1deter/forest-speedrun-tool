t0=time.time(); m=r.mark(); e2e.to_title(r.context()); pic("s3full-title"); t1=time.time(); show("scene",g.status().get("scene"),"after %.1f s"%(t1-t0))
x.ask(r,S3); r.until("the replay from the title",lambda:e2e.in_game(g) and x.on(r),120); show("replay on after %.1f s"%(time.time()-t1)); s.hold(r)
s.view(r,"FirstPerson"); g.run(*s.stand(r,2.03)); pic("s3full-eyes"); s.view(r,"Free"); over_(CL,1.8,1.8,45); pic("s3full-free"); show("clubs in the replay",alldrops())
x.leave(r); r.cheats(GodMode=True,NoEnemies=True); show("clubs after",alldrops()); near_(CL); pic("s3full-after"); show("LOG",*["\n  "+l for l in seen(m)],*["\n  "+l.split("] ",1)[-1][:200] for l in r.said(m).splitlines() if re.search("dropped|Load timing|remade",l,re.I)][:6])

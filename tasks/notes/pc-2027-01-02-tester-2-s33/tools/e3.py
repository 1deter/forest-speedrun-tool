# T-0700 6: A on the page, A on PLAY ANYWAY: one run starts
w.other_mod(r,False); mk=r.mark(); go(A,w_=.8); show("box",FO()[3]); g.run(A,"wait 0.1"); t0=time.time(); MD=g.mod("runmode")
r.until("the run", lambda: g.get(e2e.PLUGIN,MD+"._attemptOpen")=="True" and g.get(e2e.PLUGIN,g.mod("runtimer")+".Run.Recorder.State")=="Running",150)
g.run("wait 1"); show("s",round(time.time()-t0),[q.split("] ",1)[-1][:150] for q in r.said(mk).splitlines() if re.search(r"Runs tab|ATTEMPT|[Aa]ttempt .*start|Run mode: .*start|new game",q) and "Bridge" not in q][:12]); r.shot("e3"); crop_("e3",(0,0,1920,1080))

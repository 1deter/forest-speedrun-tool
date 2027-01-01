clk("5c-any","PLAY ANYWAY"); mo,ti=g.mod("runmode"),g.mod("runtimer"); t0=time.time()
try: r.until("the run",lambda: g.get(e2e.PLUGIN,mo+"._attemptOpen")=="True" and e2e.in_game(g), 50)
except Exception as e: show(str(e))
show(round(time.time()-t0),"open",g.get(e2e.PLUGIN,mo+"._attemptOpen"),"in game",e2e.in_game(g),"rec",g.get(e2e.PLUGIN,ti+".Run.Recorder.State"),"cmp",g.get(e2e.PLUGIN,ti+".BoardComparisonNow.AttemptId")); pic("5c-run")

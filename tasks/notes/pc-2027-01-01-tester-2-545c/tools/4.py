w.undo_all(r); w.open_runs(r); w.page(r,"zz-any"); w.click_run(r,2); g.run("wait 0.5"); pic("4-picked"); clk("4-compare","COMPARE"); show(texts("4-t")[:60])
k=r.mark(); clk("4-play","PLAY"); 
mo,ti=g.mod("runmode"),g.mod("runtimer")
r.until("the run",lambda: g.get(e2e.PLUGIN,mo+"._attemptOpen")=="True" and g.get(e2e.PLUGIN,ti+".Run.Recorder.State")!="", 90)
g.run("wait 3"); show("state",g.get(e2e.PLUGIN,ti+".Run.Recorder.State"),"cmp",g.get(e2e.PLUGIN,ti+".BoardComparisonNow.AttemptId")); pic("4-run"); show(errs(k))

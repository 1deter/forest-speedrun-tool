g.run("set %s %s.SelectComparison x"%(e2e.PLUGIN,"x"),errors_ok=True)
comp("Last"); show("as it stands",labs()); go("M1",six.LIVE,0.8,None,False); go("M2",six.LIVE,0.3,None,False)
g.run("restart "+six.LIVE,"wait 0.6"); show("restarted",labs()); pic("M2-restart"); started("M3-run",six.LIVE)
show(errs(mk),round(time.time()-t0))

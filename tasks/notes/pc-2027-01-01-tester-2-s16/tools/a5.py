comp("Average"); show("as it stands",labs()); go("V1",six.LIVE,0.83,None,False); g.run("restart "+six.LIVE,"wait 0.6"); show("restarted",labs()); go("V2",six.LIVE,0.0,None,False)
started("V3-run",six.LIVE); show(errs(mk),round(time.time()-t0))

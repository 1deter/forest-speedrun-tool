mk=r.mark(); h="#-22584"; pic("w4-a"); g.run("set %s TickOffSystem._entries[40]._ticked true"%h,"wait 0.6"); pic("w4-b"); g.run("wait 2"); pic("w4-c"); show(errs(mk))
CO=e2e.PLUGIN+" "+g.mod("collectibles")+"."
for k_ in ("TOTAL","G:UNIQUES/Tools and weapons"): b("call %sToggleTimerLine \"%s\""%(CO,k_))
b("call %s %s.SelectComparison Best"%(e2e.PLUGIN,g.mod("runtimer")),"set %s %s._extraCfg.Value \"\""%(e2e.PLUGIN,g.mod("practicerun")))

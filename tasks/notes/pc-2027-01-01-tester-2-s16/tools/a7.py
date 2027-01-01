go("D0",six.AGAIN,1.0,None,False); r.set("runtimer","TimeDecimals.Value","2"); go("D2",six.AGAIN,0.0)
r.set("runtimer","TimeDecimals.Value","1"); g.run("restart "+six.AGAIN,"wait 0.6"); show("1 decimal",labs()); page("D1",six.AGAIN,24); pic("D1-panel"); r.set("runtimer","TimeDecimals.Value","3")
show(errs(mk),round(time.time()-t0))

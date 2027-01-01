t0=time.time(); w17.ready(r); r.window(*m.BIG); six=r.shared("06_timer"); mk=r.mark(); six.make(r); r.option("edit.timer.decimals",3); r.option("edit.results.decimals",3); r.option("edit.results.col1","on"); r.option("edit.results.col2","on")
def res(): 
    c=[]
    for q in g.run(*["get %s %s._resCells[%d].text"%(e2e.PLUGIN,g.mod("runresults"),i) for i in range(30)],errors_ok=True): c.append("" if q.error else S.value(q).strip('"'))
    return [c[i:i+5] for i in range(0,30,5) if any(c[i:i+5])]
six.ride(r,six.FIVE,0.6); show("first",res()); pic("a0"); show("errs",errs(mk),round(time.time()-t0))

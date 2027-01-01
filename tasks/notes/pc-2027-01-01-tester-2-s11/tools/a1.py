six=r.shared("06_timer"); mk=r.mark()
def res(): 
    c=[]
    for q in g.run(*["get %s %s._resCells[%d].text"%(e2e.PLUGIN,g.mod("runresults"),i) for i in range(30)],errors_ok=True): c.append("" if q.error else S.value(q).strip('"'))
    return [c[i:i+5] for i in range(0,30,5) if any(c[i:i+5])]
for k,st in enumerate((0.9,0.3)):
    six.ride(r,six.FIVE,st); show("results",k,res()); pic("a1r%d"%k)
    g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),"wait 0.5",errors_ok=True); pic("a1p%d"%k)
    p.show(r,six.FIVE); words("a1w%d"%k); pic("a1g%d"%k)
show("errs",errs(mk))

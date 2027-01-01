PR_=e2e.PLUGIN+" "+g.mod("practicerun")+"."
def labs():
    k=int(re.search(r"\d+",g.get(e2e.PLUGIN,g.mod("practicerun")+"._markCount")).group()); o=[]
    for i in range(k):
        q=g.run(*["get %s%s[%d]%s"%(PR_,f,i,t) for f,t in (("_markText",".text"),("_markDText",".text"),("_markT",""))],errors_ok=True); o.append(tuple(S.value(v) for v in q))
    return o
def rest(tag): g.run("restart "+six.FIVE,"wait 0.6"); show(tag,"restarted",labs()[:6]); pic(tag)
try:
    for d_ in (3,2,1):
        r.set("runtimer","TimeDecimals.Value",str(d_)); g.run("wait 0.4"); rest("D%d"%d_); p.show(r,six.FIVE); show("page",d_,table("D%dt"%d_)[4:28]); g.run("tab close","wait 0.3")
finally: r.set("runtimer","TimeDecimals.Value","3")
# a new best: LIVE, slow then fast
def go(tag,stall):
    six.place(r,six.LIVE); g.run("axis Vertical 1 0.5","wait 0.55",*(["wait %.2f"%stall] if stall else []))
    six.finish(r,six.LIVE); show(tag,"finished",labs()); show(tag,"finish screen",res()); closeres(); p.show(r,six.LIVE); show(tag,"page",table(tag+"t")[4:12]); g.run("tab close","wait 0.3")
go("N1",1.0); go("N2",0); g.run("restart "+six.LIVE,"wait 0.6"); show("restarted",labs()); pic("N2")
show(errs(mk),round(time.time()-t0))

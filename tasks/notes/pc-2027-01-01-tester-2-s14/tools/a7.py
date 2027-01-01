PR_=e2e.PLUGIN+" "+g.mod("practicerun")+"."
def labs():
    k=int(re.search(r"\d+",g.get(e2e.PLUGIN,g.mod("practicerun")+"._markCount")).group()); o=[]
    for i in range(k):
        q=g.run(*["get %s%s[%d]%s"%(PR_,f,i,t) for f,t in (("_markText",".text"),("_markDText",".text"),("_markT",""))],errors_ok=True); o.append(tuple(S.value(v) for v in q))
    return o
def go(tag,stall):
    six.place(r,six.FIVE); g.run("axis Vertical 1 0.5","wait 0.55",*(["wait %.2f"%stall] if stall else []))
    six.west(r,634.2); show(tag,"before the end",labs()); pic(tag+"-mid")
    six.finish(r,six.FIVE); show(tag,"finished",labs()); show(tag,"finish screen",res()); pic(tag+"-end"); closeres(); show(tag,"closed",labs()); pic(tag+"-panel")
    p.show(r,six.FIVE); show(tag,"page",table(tag+"t")[:40]); g.run("tab close","wait 0.3")
go("L1",0.37); go("L2",0.9)
show(errs(mk),round(time.time()-t0))

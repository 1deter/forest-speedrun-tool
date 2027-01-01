t0=time.time(); mk=r.mark()
PR_=e2e.PLUGIN+" "+g.mod("practicerun")+"."
def labs():
    k=int(re.search(r"\d+",g.get(e2e.PLUGIN,g.mod("practicerun")+"._markCount")).group()); o=[]
    for i in range(k):
        q=g.run(*["get %s%s[%d]%s"%(PR_,f,i,t) for f,t in (("_markText",".text"),("_markDText",".text"),("_markT",""),("_markD",""),("_markDText",".color"))],errors_ok=True); o.append(tuple((S.value(v) or v.error) if not v.error else "-" for v in q))
    return o
def page(tag,sid,n=34): p.show(r,sid); show(tag,"page",table(tag+"t")[:n]); pic(tag+"-page"); g.run("tab close","wait 0.3")
def go(tag,sid,stall,mid=None,pg=True):
    six.place(r,sid); show(tag,"before the start",labs()); g.run("axis Vertical 1 0.5","wait 0.55",*(["wait %.2f"%stall] if stall else []))
    if mid: six.west(r,mid); show(tag,"on the way",labs()); pic(tag+"-mid")
    six.finish(r,sid); show(tag,"finished",labs()); show(tag,"finish screen",res()); pic(tag+"-end"); closeres(); pic(tag+"-closed")
    if pg: page(tag,sid)
def comp(v): g.run("call %s %s.SelectComparison %s"%(e2e.PLUGIN,g.mod("runtimer"),v),"wait 0.5"); show("Compare to",g.get(e2e.PLUGIN,g.mod("runtimer")+".ReferenceKind"))
def started(tag,sid): six.place(r,sid); g.run("axis Vertical 1 0.5","wait 0.6"); show(tag,"clock runs, before the checkpoint",labs(),"clock",g.get(e2e.PLUGIN,g.mod("runtimer")+".Run.Recorder.Elapsed")); pic(tag); six.abort(r)

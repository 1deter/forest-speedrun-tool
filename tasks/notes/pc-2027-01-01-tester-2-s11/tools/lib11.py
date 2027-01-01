six=r.shared("06_timer")
def res(n=30): 
    c=[]
    for q in g.run(*["get %s %s._resCells[%d].text"%(e2e.PLUGIN,g.mod("runresults"),i) for i in range(n)],errors_ok=True): c.append("" if q.error else S.value(q).strip('"'))
    return [c[i:i+5] for i in range(0,n,5) if any(c[i:i+5])]
def closeres(): g.run("call %s %s.CloseResults"%(e2e.PLUGIN,g.mod("runresults")),"wait 0.5",errors_ok=True)
def long_(sid,stall):
    six.place(r,sid); g.run("axis Vertical 1 0.5","wait 0.55")
    while stall>0: d=min(15,stall); g.run("wait %.2f"%d); stall-=d
    six.finish(r,sid)
def table(n):
    f=fr(n); t=[x_[0].text.strip() for x_ in f.texts() if x_[0].text.strip()]; i=t.index("SPLIT") if "SPLIT" in t else 0; return t[i:]
def sel():
    q=g.run("get %s %s._selected.Id"%(e2e.PLUGIN,g.mod("practice")),errors_ok=True)[0]; return "none" if q.error else S.value(q)
def onpage(n): show(n,"page",p.field(r,"_page"),"on",p.field(r,"_onId"),"sel",sel(),"first",p.field(r,"_onFirst"))

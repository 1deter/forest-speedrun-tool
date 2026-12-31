t0=time.time()
def ctr(fr,word,n=0,minx=0):
    c=[t[0].ink for t in fr.texts() if t[0].text.strip().upper()==word.upper() and t[0].ink[0]>=minx]
    return (round(c[n][0]+c[n][2]/2),round(c[n][1]+c[n][3]/2)) if len(c)>n else None
C=lambda: r.g.get(e2e.PLUGIN,r.g.mod("runtimer")+"._compareCfg.Value")
NOTE=lambda: r.g.get(e2e.PLUGIN,r.g.mod("practicerun")+"._cmpItemsFor")
def names(fr): return [(t[0].text.strip(),[round(v) for v in t[0].ink]) for t in fr.texts()]
show("compare is",C())
r.real("key",0.3,"1f",0.05); r.g.run("wait 0.4"); show("typed s",[a for a,_ in L.rows(r)]); r.real("key",0.3,"0e",0.05); r.g.run("wait 0.4")
fr=m.take(r,"cl",1); show(names(fr)[:20])
at=next(((round(i[0]+i[2]/2),round(i[1]+i[3]/2)) for w,i in names(fr) if "Other A" in w),None); show(at)
r.real("click",0.3,at[0],at[1],"left",0.06); r.g.run("wait 1"); show("line open",L.is_open(r),"said",L.state(r)["said"],"compare",C()); pic("cmp-otherA")
b("get %s %s._cmpName"%(e2e.PLUGIN,r.g.mod("practicerun")))
L.close(r); L.open_line(r); L.put(r,"compare "); show(L.rows(r)); L.close(r)
show(L.do(r,"compare average")); L.open_line(r); L.put(r,"compare "); show(L.rows(r)); pic("cmp-avg"); L.close(r)
show("s",round(time.time()-t0))

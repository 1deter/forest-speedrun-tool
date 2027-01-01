t0=time.time(); sid="e2e-t2285-log"; x.leave(r); y=x.calm(r); fr_={}
def throw(tag):
    def go(r,out):
        S.longest(r); g.run("press Fire1","wait 2.2"); fr_[tag]=S.longest(r)
    return go
def log_(r,out):
    g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z-2),*S.tilt(20)); g.run("call static:TheForest.Utils.LocalPlayer Inventory.Logs.Lift","wait 1"); had=S.value(g.run("get %s Inventory.Logs.Amount"%LP,errors_ok=True)[0]); g.run("press Drop","wait 2.5"); show("logs in hand",had,"after the key",S.value(g.run("get %s Inventory.Logs.Amount"%LP,errors_ok=True)[0]))
LP="static:TheForest.Utils.LocalPlayer"; mk=r.mark()
out=S.film(r,sid,[(0.6,log_,"log"),(0,lit((F.X+2,F.Z-2),300,30),None),(0,throw("run 1"),"fire"),(0,("wait 4",),None),(0,lit((F.X+6,F.Z+2),300,30),None),(0,throw("run 2"),None),(0,("wait 3",),None)],state={"hands":True})
show("lit",out.get("lit")); show("record",S.recorded(out,"props")[:1],errs(mk)[:3])
m2=S.show(r,sid); S.beside(r,out,("log","fire"),"log and fire as in the run",crop=None); show([l[22:170] for l in r.said(m2).splitlines() if re.search("copy made|is not shown|part\\(s\\) in the run",l) and "Bridge #" not in l][:7]); S.over(r,m2)
g.run("call %s %s.AbortRun"%(e2e.PLUGIN,g.mod("practicerun")),errors_ok=True)
for k in (1,2):
    lit((F.X+2+4*(k-1),F.Z-2+4*(k-1)),300,30)(r,{}); throw("no run %d"%k)(r,{}); g.run("wait 2")
show("longest frame, ms",fr_,round(time.time()-t0))

GR="static:TheForest.Utils.Scene HudGui.Grid"; TK="static:ForestOverlay.Game.AllocationTracker"
if g.get(TK,"Counting")!="True": g.run("call %s %s.ToggleAllocations"%(e2e.PLUGIN,g.mod("debugview")),"wait 0.5")
show("counting",g.get(TK,"Counting"))
def lines60(sid,on):
    def first(r,out): g.run("call %s.gameObject.SetActive %s"%(GR,"true" if on else "false")); show("grid",g.get(GR.split()[0],"HudGui.Grid.gameObject.activeSelf"))
    mk=r.mark(); out=S.film(r,sid,[(0.3,first,None),(5,("wait 0.1",),"early"),(57,("wait 0.1",),"late")],state={"hands":True}); g.run("call %s.gameObject.SetActive true"%GR,errors_ok=True)
    p=x.files(r).runs(sid)[-1]; show(sid,"file",p.stat().st_size if hasattr(p,"stat") else __import__("os").path.getsize(str(p)),str(p)[-60:]); show([l[-1500:] for l in r.said(mk).splitlines() if "Run memory" in l and "Bridge #" not in l],errs(mk)[:3])
lines60("e2e-t1603-none",False)

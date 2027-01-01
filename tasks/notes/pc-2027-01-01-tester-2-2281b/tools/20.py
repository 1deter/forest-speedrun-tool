GR="static:TheForest.Utils.Scene HudGui.Grid"; TK="static:ForestOverlay.Game.AllocationTracker"; INV="static:TheForest.Utils.LocalPlayer Inventory"
if g.get(TK,"Counting")!="True": g.run("call %s %s.ToggleAllocations"%(e2e.PLUGIN,g.mod("debugview")),"wait 0.5")
SK=ids("^Stick$"); show("stick",SK,"counting",g.get(TK,"Counting")); K_=list(SK.values())[0]
def grid(on): g.run("call %s.gameObject.SetActive %s"%(GR,"true" if on else "false"),errors_ok=True); show("grid",g.get(GR.split()[0],"HudGui.Grid.gameObject.activeSelf"))
def amount(): return S.value(g.run("call %s.AmountOf %s false"%(INV,K_),errors_ok=True)[0]) 
def film60(sid,acts,armed=None):
    mk=r.mark(); out=S.film(r,sid,acts,state={"hands":True},armed=armed); p=x.files(r).runs(sid)[-1]; show(sid,"file",p); show([l[-700:] for l in r.said(mk).splitlines() if re.search(r"Run memory|\] Perf \(|Frame time",l) and "Bridge #" not in l][-6:],errs(mk)[:3])

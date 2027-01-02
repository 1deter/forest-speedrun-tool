# step 7 the oar once, then 8 at the oar: RESTART to a state from before the raft, E hammered over the load
b.clean(r); g.run("wait 1"); clock.make_state(r,"e2e-s28-land",LAND,hands=True,start="manual"); fr_("captured")
def alive(t):
    q=g.run("get static:TheForest.Utils.LocalPlayer GameObject.activeInHierarchy","get static:TheForest.Utils.LocalPlayer Stats.Health","get static:TheForest.Utils.LocalPlayer Stats.Dead",errors_ok=True); show(t,[(v.error or S.value(v)) for v in q])
for k,hm in enumerate((False,True,True,True)):
    raft(); h=seat(); row(h,3); fr_("rowing"); mk=r.mark()
    if hm: show("E pressed",hammer("restart e2e-s28-land"))
    else: g.run("restart e2e-s28-land","wait 1",timeout=300,errors_ok=True)
    fr_("RESTART"+(" with E" if hm else "")); alive("   he"); r.shot("o%d"%k); walk(); fr_("   after the walk"); show(errs(mk)[:3],tells(mk),"rafts left",len(rafts()))
sheet("o",["o0","o1","o2","o3"],4,".png"); i=Image.open(r.folder/"o.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s28-o.jpg")

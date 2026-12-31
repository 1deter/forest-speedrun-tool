t0=time.time()
DD="static:ForestOverlay.Core.Dropdown"
def cur():
    if r.g.get(DD,"_open._pick.Count")=="" : return "none open"
    return [r.g.get(DD,"_open."+q) for q in ("_pick.ShownRows","_pick.Count","_coverSide")]
def any_(): return r.g.get(DD,"AnyOpen")
def gen(tag,at,letters,wheel=2):
    clk2(at); a=(any_(),cur()); r.shot(tag+"-1")
    r.real("hover",0.2,round(at[0]),round(at[1])+90); r.real("wheel",0.2,wheel,-120,0.15); r.g.run("wait 0.3"); r.shot(tag+"-w")
    for k in letters: r.real("key",0.1,k,0.05)
    r.g.run("wait 0.4"); bb=(any_(),cur()); r.shot(tag+"-2")
    r.real("key",0.2,"01",0.06); r.g.run("wait 0.6"); r.shot(tag+"-3")
    show(tag,"clicked",a,"typed",bb,"after ESC any open",any_(),"menu",r.g.get(e2e.PLUGIN,r.g.mod("mainwindow")+".PanelOpen"))
for kind,ls in (("ITEM",["1e","2d"]),("EVENT",["1f"])):
    clk2(ctr(m.take(r,"k",1),kind),0.8)
    if any_()=="True": show(kind,"list opened by the kind's click"); r.real("key",0.2,"01",0.06); r.g.run("wait 0.4")
    fr=m.take(r,"k2",1); show([n for n in names(fr) if n[1][0]>1180 and 500<n[1][1]<660])
    at=ctr(fr,"Item" if kind=="ITEM" else "Event",0,1200); show(kind,at)
    if at: gen("cp"+kind.lower(),at,ls)
show("s",round(time.time()-t0))

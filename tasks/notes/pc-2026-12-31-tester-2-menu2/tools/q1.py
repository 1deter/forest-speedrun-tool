t0=time.time()
w=P.load_file(e2e.ROOT/"tests"/"rounds"/"01_run_menus.py","r1h"); T=lambda f:w.tab(r,f)
DD="static:ForestOverlay.Core.Dropdown"; any_=lambda: r.g.get(DD,"AnyOpen")
w.undo_all(r); r.window(1920,1080); w.open_runs(r); w.page(r,"zz-any"); r.shot("rp0")
for f,l in (("_ddDiff","31"),("_ddSpawn","1e"),("_ddCmp","1e")):
    try:
        xy=w.middle(r,f+"._rowRect"); w.click(r,*xy); a=(T(f+".IsOpen"),T(f+"._pick.ShownRows"),T(f+"._pick.Count")); r.shot("rl%s-1"%f)
        r.real("wheel",0.2,2,-120,0.15); r.real("key",0.1,l,0.05); r.g.run("wait 0.4"); bb=T(f+"._pick.Count"); r.shot("rl%s-2"%f)
        r.real("key",0.2,"01",0.06); r.g.run("wait 0.5"); show(f,xy,"clicked",a,"typed",bb,"ESC any open",any_(),"on list",T("_nav.OnList"))
    except Exception as e: show(f,"stopped",str(e)[:200])
show("s",round(time.time()-t0))

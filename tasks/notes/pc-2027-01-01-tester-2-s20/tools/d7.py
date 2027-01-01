t0=time.time(); mk=r.mark(); h=r.shared("47_edit_hud"); hl=h.lib(r); act=lambda: hl.hud(r,"_activeCfg.Value")
K("01",0.5); show("renaming",hl.hud(r,"_renaming"),act()); mine=act()
if mine=="New profile":
    if hl.hud(r,"_profileDd.IsOpen")!="True": hl.click(r,m.take(r,"q0",1),mine)
    f1=m.take(r,"q1",1); hl.click(r,f1,"DELETE",wait=0.3); f2=m.take(r,"q2",1); g.run("wait 3.2"); hl.click(r,m.take(r,"q3",1),"DELETE",wait=0.4); hl.click(r,f2,"SURE?"); show("profiles",hl.hud(r,"_names.Count"),act())
g.run("call "+hl.path(r,hl.HUD+".StopEditing"),"tab close","wait 0.3"); r.g.run("wait 0.2")
# T-2197 7: two spots of one name, one deleted by typing its name and id
A=f=r.load("08_first_move"); y=f.ground(g,f.X,f.Z)
for q in ("e2e-twin-a","e2e-twin-b"):
    if not xf.in_list(r,q): e2e.segments(r.context(),f.spot(q,f.X,y+0.1,f.Z))
g.run("call %s RenameX"%e2e.PLUGIN,errors_ok=True); L.open_line(r); L.put(r,"deletespot e2e-twin"); show(L.state(r)); L.close(r)
show(errs(mk),round(time.time()-t0))

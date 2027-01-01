t0=time.time(); mk=r.mark(); f=r.load("08_first_move"); y=f.ground(g,f.X,f.Z)
step("23_typed_spots","1d")
# 4: a full run spot, a start of a new game
r.site.category("zz-any",w.SITE["zz-any"])
if not xf.in_list(r,"e2e-fullrun"): e2e.segments(r.context(),f.spot("e2e-fullrun",f.X,y+0.1,f.Z,more="run = zz-any\nnewgame = Hard planecrashPos3"))
show("in list",xf.in_list(r,"e2e-fullrun"))
g.run("tab close","select e2e-fullrun","wait 0.3"); show("sel",sel()); show("IsFullRun",g.run("call %s %s.IsFullRun %s"%(e2e.PLUGIN,g.mod("practice"),p.handle(r,"_selected")),errors_ok=True)[0].lines[-1:])
L.open_line(r); L.put(r,"starthere e2e-full"); show("offered",L.rows(r)[:3]); L.close(r)
L.open_line(r); L.put(r,"renamespot e2e-full"); show("rename offered",L.rows(r)[:3]); L.close(r)
for q in ("starthere","starthere e2e-fullrun","sendspot"): show(q,"->",L.do(r,q,2)); 
r.shot("e2full"); p.show(r,"e2e-fullrun",p.EDIT); words("e2w"); show(errs(mk),round(time.time()-t0))

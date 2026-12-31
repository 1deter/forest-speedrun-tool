A=s.known(r,"e2e-tao-sap")["at"]; W=A["walked"]["t"]; show("watcher",d.here(r)); m=s.show(r,"e2e-tao-sap"); s.view(r,"FirstPerson")
for n,t in (("short",W-0.75),("20m",A["back0"]["t"]+1.0),("49m",A["back2"]["t"])):
    g.run(*jump(t),"wait 3"); q=vals("get %s"%x.first(r).CAMERA.replace("get ","")); show(n,"from t",round(t,2),"camera",q); sap("before")
    g.run(*jump(W),"wait %.1f"%(1.5 if n=="short" else 3)); r.shot("2-"+n); show("  after",st()); sap("after")
    g.run(*jump(t),"wait 3"); g.run(*jump(W)); show("  again:",world(4,0.05)); show("  ",st())
show(errs(m))

W="static:ForestOverlay.Game.WatchCost Frames."
def go9(lines):
    L_=r.shared("line"); x.ends_with_step(r); L_.open_line(r); L_.put(r,"watch e2e-t546-c"); q=g.run("call %s %s.Enter false"%(e2e.PLUGIN,g.mod("commandline")),*lines,timeout=90,errors_ok=True); g.run("wait 3"); on=x.on(r); end(); g.run("wait 4"); return on,q[1:]
on,q=go9(["get "+W+b+".Names[%d]"%j for k in range(12) for j in (0,1,2,3) for b in ("_now","_before")])
show("on",on,[("%s"%c.cmd.split("Frames.")[1],s.value(c)) for c in q if not c.error][:60])

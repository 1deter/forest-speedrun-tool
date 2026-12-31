def snap(tag):
    root=keep()["p4r"]; r.shot(tag); a=(vals("get %s Transform.position"%root,"get %s GameObject.activeInHierarchy"%root),parts(root)[0],near_items()); show(tag,zone(keep()["c"]),*a); show("   ",[z for z in inside(root) if not z.startswith("  ")],sub(root)[-1]); return a
g.run("press Take","wait 1.2"); m=r.mark(); a=snap("13-taken"); show("here",d.here(r))
s.show(r,"e2e-tao-sap"); g.run(*jump(3.38),"wait 2",TOG,"wait 3",TOG); show("in the replay",zone(keep()["c"])); r.shot("13-replay")
g.run("call %s %s.ToggleReplayCamera"%(e2e.PLUGIN,g.mod(x.RUN)),"wait 1"); c=snap("13-esc1"); time.sleep(5); c=snap("13-esc6"); show("SAME as before WATCH:",a==c,"on",x.on(r),d.here(r),errs(m))

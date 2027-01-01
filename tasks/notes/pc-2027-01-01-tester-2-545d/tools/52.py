x=r.shared("replays"); B=r.shared("buildings"); me="%s %s"%(e2e.PLUGIN,g.mod("practicerun")); SP,KS,PL=r.keep51
if x.running(r): g.run("call %s %s.AbortRun"%(e2e.PLUGIN,g.mod("runtimer")),"wait 1",errors_ok=True)
show("run going",x.running(r)); had=int(x.get(r,"_recFiles.Count") or 0); k=r.mark(); P0=(590.0,-690.0)
g.run(*B.look_at(*P0,back=10)); g.run("call %s.ToggleRecording"%me,"wait 1"); pic("52-rec"); t0=time.time(); show("wall",B.put(r,"Wall",*P0,back=10)); g.run("wait 2"); t1=time.time(); pic("52-live"); g.run("call %s.ToggleRecording"%me,"wait 1.5"); n=int(x.get(r,"_recFiles.Count") or 0); show("recordings",had,n,x.get(r,"_takeStatus"))
if n==had+1:
    x.ends_with_step(r); g.run("call %s.WatchRecording %d"%(me,n-1),"wait 1"); r.until("replay",lambda: x.on(r),40)
    H=me+"."
    T=float(x.get(r,"_clock.Duration") or 0) if g.run("get %s_clock.Duration"%H,errors_ok=True)[0].error is None else t1-t0+2; show("length",T)
    for nm,t in (("52-w0",1.0),("52-w1",max(2,(t1-t0)*0.97))): g.run("set %s_clock.Paused true"%H,"set %s_camSnap true"%H,"set %s_clock.T %.3f"%(H,t),"wait 1.2"); r.shot(nm)
show([l.split("] ",1)[-1][:200] for l in r.said(k).splitlines() if ("uildings:" in l or "Replay: " in l) and "Bridge" not in l][:10],errs(k)); show("newest file",x.get(r,"_recFiles[%d]"%(n-1))[-90:])

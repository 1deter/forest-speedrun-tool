sb=r.shared("side_by_side"); x=r.shared("replays"); r.set("practicerun","_replayMarkersCfg.Value","true")
six.place(r,six.AGAIN); six.west(r,643.5)
for it in (80,51,80): g.run(*([sb.equip(it)] if isinstance(sb.equip(it),str) else list(sb.equip(it))),"wait 1.2",errors_ok=True)
six.finish(r,six.AGAIN); closeres()
x.watch(r,six.AGAIN); sb.hold(r); g.run(*sb.stand(r,0.2)); g.run("wait 0.5")
for s_ in ((1920,1080),(2560,1440),(1440,1080)):
    r.window(*s_); g.run("wait 0.8"); f=fr("mk%d"%s_[0]); show(s_,[(t[0].text,[round(v) for v in t[0].ink],round(t[0].size)) for t in f.texts() if 120<t[0].ink[1]<s_[1]*0.85 and t[0].ink[0]<s_[0]*0.7][:16]); pic("mk-%d"%s_[0]); show("over each other",m.M.overlaps(f)[:6])
r.window(*m.BIG); x.leave(r); show(errs(mk),round(time.time()-t0))

import importlib
sb=r.shared("side_by_side"); x=r.shared("replays"); b_=lambda q: g.run(*([q] if isinstance(q,str) else list(q)),"wait 0.8",errors_ok=True)
r.set("practicerun","_extraCfg.Value",'"last"'); r.set("practicerun","_showLines","true")
six.place(r,six.FIVE); six.west(r,643.5)
for it in (80,51,80): b_(sb.equip(it)); g.run("wait 0.6")
b_(sb.add(57,1)); six.finish(r,six.FIVE); closeres()
g.run("restart "+six.FIVE,"wait 0.8")
for s_ in ((1920,1080),(2560,1440)):
    r.window(*s_); g.run("wait 0.8"); f=fr("ex%d"%s_[0]); show(s_,"labels",[(t[0].text,[round(v) for v in t[0].ink],round(t[0].size)) for t in f.texts() if "m/s" in t[0].text or t[0].text.strip().upper() in ("LAST","BEST","PB","LAST RUN")]); pic("ex-%d"%s_[0]); show("over each other",m.M.overlaps(f)[:6])
r.window(*m.BIG); show(errs(mk),round(time.time()-t0))

# step 10: On the site off by the mouse, BACK then yes; step 8: the site down, downloadspot and a space
mk=r.mark(); clk("j1","On the site"); show("box",p.box(r)); clk("j2","BACK",last=False); show("box",p.box(r)); clk("j3","On the site"); show("box",p.box(r))
f=fr("j3w"); show([t[0].text.strip() for t in f.texts() if t[0].text.strip()][-14:]); b_=[w_ for w_ in ("DELETE","REMOVE","TAKE OFF") if find("j3x",w_)]
clk("j4",b_[0]); r.until("answer",lambda:"Delete: '" in r.said(mk),30); g.run("wait 1.5"); words("j5"); r.shot("j5"); show([l[22:200] for l in r.said(mk).splitlines() if "Delete:" in l],xf.in_list(r,w17.MINE)); g.run("tab close","wait 0.4")
r.site.down=True; g.run("call %s %s.WebInvalidate"%(e2e.PLUGIN,g.mod("community")),"wait 0.5",errors_ok=True); m2=r.mark(); L.open_line(r); L.put(r,"downloadspot "); g.run("wait 4"); show("down",L.state(r),L.rows(r)[:6]); r.shot("k1"); L.close(r); show([l[22:200] for l in r.said(m2).splitlines() if "Bridge" not in l][-3:])
r.site.down=False; show("errs",errs(mk))

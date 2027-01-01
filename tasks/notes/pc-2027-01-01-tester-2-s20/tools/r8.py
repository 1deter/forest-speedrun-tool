mk=r.mark(); show("running",C.running(r),C.is_open(r)); f0=m.take(r,"q1",1)
def cl(word):
    i=[t[0].ink for t in f0.texts() if t[0].text.strip()==word][-1]; r.real("click",0.1,int(i[0]+i[2]/2),int(i[1]+i[3]/2)); g.run("wait 1")
cl("WATCH"); r.shot("q2"); f1=m.take(r,"q3",1); show("after WATCH",[t[0].text.strip() for t in f1.texts() if "after this" in t[0].text.lower() or "spawn" in t[0].text.lower()],g.run("get %s %s.PanelOpen"%(e2e.PLUGIN,g.mod("mainwindow")))[0].lines[-1:]); show([l[22:200] for l in r.said(mk).splitlines() if "Bridge" not in l and l.strip()][:6]); f0=f1
cl("COMPARE"); f2=m.take(r,"q4",1); show("after COMPARE",[t[0].text.strip() for t in f2.texts() if "after this" in t[0].text.lower() or "spawn" in t[0].text.lower()]); show([v for v in w.many(r,"_spawn","_pickMsg","_difficulty")]); i=Image.open(r.folder/"q4.png").convert("RGB"); i.crop((950,270,1900,900)).save(str(r.folder/"q4.jpg"),quality=85); show(errs(mk))

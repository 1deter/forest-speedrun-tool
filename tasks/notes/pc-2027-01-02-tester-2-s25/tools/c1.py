# T-2889 1: RESTART at the oar, the raft not in the state
b.clean(r); g.run("wait 1"); clock.make_state(r,"e2e-s25-land",LAND,hands=True,start="manual"); fr_("captured")
raft(); h=seat(); z0=rafts()[0][1]; row(h,4); fr_("rowing"); show("raft",z0,rafts()[0][1]); r.shot("o1-row"); mk=r.mark(); q=g.run("restart e2e-s25-land","wait 0.5",timeout=300,errors_ok=True); show([v.error for v in q if v.error]); fr_("RESTART"); r.shot("o1-at"); walk(); g.run("wait 1"); fr_("2 s on"); r.shot("o1-on"); show(says(mk),"rafts left",rafts(),errs(mk)[:3])
sheet("o1",["o1-row","o1-at","o1-on"],3,".png"); i=Image.open(r.folder/"o1.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s25-o1.jpg",quality=85)

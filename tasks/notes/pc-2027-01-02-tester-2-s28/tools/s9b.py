b.clean(r); e=b.put(r,"Crane",640,-712,back=8); show(e or "built"); gh=[q for q in ghosts() if "Crane" in q[1]]
if gh: g.run(b.ALL.probe("Build",gh[0][2],gh[0][3],6),"wait 3",errors_ok=True,timeout=60)
c=S.nearest(r,"CraneTrigger",60)[0][0]; g.run("call %s CraneTrigger._platformTr.Translate 0 %.2f 0"%(c,97.9-44.54),"wait 1",errors_ok=True)
onit(); onit(); T_(); cs("on it, capture here"); g.run("capture e2e-s28-atcr",timeout=240,errors_ok=True); g.run("wait 1"); T_(); cs("let go by hand")
for how,l,w_ in (("Quick",[],1.5),("Full",["load"],4)):
    g.run("tp 655 %.2f -700 270"%(LAND[1]+.2),"wait 1.2"); mk=r.mark(); q=g.run(" ".join(["restore e2e-s28-atcr"]+l),"wait %g"%w_,timeout=300,errors_ok=True); fr_("state at the crane, %s load"%how); show([v.error for v in q if v.error],errs(mk)[:3],tells(mk)); r.shot("s-cr"+how); walk(); fr_("   after the walk")
sheet("s",["s-thQuick","s-thFull","s-crQuick","s-crFull"],4,".png"); i=Image.open(r.folder/"s.jpg"); i.resize((1200,int(i.height*1200/i.width))).save("C:/ForestCopies/s28-s.jpg")

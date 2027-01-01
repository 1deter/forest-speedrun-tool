M=r.shared("38_hit_broken"); S=M.side(r); BB=M.built(r); W=M.A; was,r.step=r.step,"38-12"; BB.clean(r); BB.must(r,"LogHolder",*W,back=9)
for k in ("MultiHolder","ItemHolder","LogHolder"): show(k,[l[:120] for l in g.run("type %s 30 max=5"%k,errors_ok=True)[0].lines])
g.run("get static:TheForest.Utils.Scene HudGui.HolderWidgets",errors_ok=True)
for d in (3.5,3,2.5): g.run(BB.ALL.probe("Stand",W[0],W[1]-d,0),*S.tilt(15),"wait 1"); show(d,BB.shows(r,BB.LOGS)); r.shot("38-12-%g"%d)
r.step=was

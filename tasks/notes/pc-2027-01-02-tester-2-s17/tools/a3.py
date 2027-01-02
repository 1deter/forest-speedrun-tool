g.run("tp 441 75 90.1 270","wait 5")
for k_ in ("CutBush2","CutPlant","touchBendingCollisionGS","touchBendingCollisionGSMultiple"):
    show(k_,[l[:130] for l in g.run("type %s 60 max=40"%k_,errors_ok=True)[0].lines if "ern" in l or "object(s)" in l][:8])
show([l[:130] for l in g.run("type LOD_Base 40 max=80",errors_ok=True)[0].lines if "ern" in l][:8])
pic("fern0")

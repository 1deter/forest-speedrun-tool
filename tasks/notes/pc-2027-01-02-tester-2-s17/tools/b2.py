g.run("tp 828 99 -707 270","wait 5")
show("pickups",[(h,tuple(round(v,1) for v in p_)) for h,p_ in S.nearest(r,"PickUp",150,"ushroom")][:12])
l=[q.strip()[:140] for q in g.run("type LOD_Base 150 max=900",errors_ok=True)[0].lines if re.search("ushroom|hantere|berry|berries|cap|angita|eer",q,re.I)]; show(len(l),l[:14])
show([q.strip()[:130] for q in g.run("type PickUp 60 max=60",errors_ok=True)[0].lines][:30])

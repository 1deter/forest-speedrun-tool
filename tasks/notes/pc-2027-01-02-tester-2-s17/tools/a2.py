for w_ in ("fern","Fern"):
    show(w_,[(h,tuple(round(v,1) for v in p_)) for h,p_ in S.nearest(r,"CutBush2",2000,w_)][:5])
show([(q.lines[:12] or q.error) for q in g.run("type CutBush2 300 max=12","type touchBendingCollisionGS 400 max=12","type touchBendingCollisionGSMultiple 400 max=6",errors_ok=True)])

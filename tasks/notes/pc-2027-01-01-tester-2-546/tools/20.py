M=r.shared("38_hit_broken"); S=M.side(r); BB=M.built(r); W=M.B; SID="e2e-r38-wall3"; was,r.step=r.step,"38-10"
def hp(): 
    f=[(k,BB.of(r,k,*W,5)) for k in ("BuildingHealth","StructureHealth","WallChunkHealth")]
    return [(k,x[0][0],[g.run("get %s %s.%s"%(x[0][0],k,m_),errors_ok=True)[0].lines[:1] for m_ in ("Hp","_hp")]) for k,x in f if x]
def many(r,out):
    show("health",hp())
    for d,t_ in ((1.6,15),(1.1,15),(1.1,35),(0.9,0)):
        g.run(BB.ALL.probe("Stand",W[0],W[1]-d,0),*S.tilt(t_),"wait 0.8",*["press Fire1","wait 1.4"]*4,timeout=60)
        n="wall3-%g-%g"%(d,t_); BB.seen(n,*W,7)(r,out); show(n,"changed",BB.changed(r,"wall3",n),hp()); out["n"]=n
        if BB.changed(r,"wall3",n): return
BB.clean(r)
out=S.film(r,SID,[(1.5,M.stand(W,6),None),(0,BB.seen("wall3",*W),None),(0,many,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":M.before(("Wall",W))})
mk=S.show(r,SID); BB.same(r,out,("wall3",out["n"]),"a wall hit with a real axe"); S.beside(r,out,("wall3",out["n"]),"leans as in the run",crop=None); S.over(r,mk); r.step=was

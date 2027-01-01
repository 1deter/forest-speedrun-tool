M=r.shared("38_hit_broken"); S=M.side(r); BB=M.built(r); W=M.B; SID="e2e-r38-wallmore"
was,r.step=r.step,"38-5"
def many(r,out):
    r.g.run(BB.ALL.probe("Stand",W[0],W[1]-1.6,0),"wait 1",*["press Fire1","wait 1.4"]*14,timeout=60)
    BB.seen("wall-hit",*W,7)(r,out)
BB.clean(r)
out=S.film(r,SID,[(1.5,M.stand(W,6),None),(0,BB.seen("wall",*W),None),(0,many,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":M.before(("Wall",W))})
mk=S.show(r,SID)
if BB.did(r,"wall","wall-hit","fourteen strokes"): BB.same(r,out,("wall","wall-hit"),"a wall, fourteen strokes of a real axe")
S.beside(r,out,("wall","wall-hit"),"the hit logs lean as in the run, no heap",crop=None)
S.over(r,mk); r.step=was

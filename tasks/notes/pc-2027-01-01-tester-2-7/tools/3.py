# T-2276 5 and 6: the words beside an open bag, the bag shut, third person and FREE CAM
SID="e2e-7-view"; out=S.known(r,SID); mk=S.show(r,SID); t={k:v["t"] for k,v in out["at"].items()}
for n,q in (("before",t["bag"]-1.9),("bag",t["bag"]),("bag2",t["bag"]+1.2),("out",t["out"])):
    g.run(*S.stand(r,q)); S.faded(r); show(n,r.shot("w-"+n))
for v in ("ThirdPerson","Free"): S.view(r,v); g.run(*S.stand(r,t["bag"])); S.faded(r); show(v,r.shot("w-"+v))
S.view(r,"FirstPerson"); S.over(r,mk); show(errs(mk))

# the long run watched: pictures at its moments, the shake of both blasts in first person, then in FREE CAM
SID="e2e-6-long"; out=S.known(r,SID); mk=S.show(r,SID)
S.beside(r,out,("prompt","let-go","waits","held","lit"),"the prompt and its ring",crop=MID)
S.beside(r,out,("bag","bag-late","shut"),"the bag",crop=None)
for sight in ("FirstPerson","Free"):
    S.view(r,sight)
    for n,t0 in (("near",19.5),("far",32.5)):
        q=rtr(t0,3.5); s_=shakes(q); show(sight,n,len(q),"readings",q[0][0],"to",q[-1][0],"jumps",s_[:14],len(s_))
S.view(r,"ThirdPerson"); g.run(*S.stand(r,out["at"]["waits"]["t"])); r.shot("tp-waits")
S.view(r,"FirstPerson"); S.over(r,mk)

# T-2287 5: the cannibal's replay, every flame count from the burn to past the swap
S.show(r,"e2e-s25-cann"); S.view(r,"FirstPerson"); g.run(*S.stand(r,8.0)); g.run("call %s._clock.TogglePause"%RC); o=[]; z=time.time()
while time.time()-z<8.3:
    q=g.run(*([CK,"find EnemyFire 90 max=60"]*6),errors_ok=True); o+=[(round(S.number(q[i]),2),sum("#" in l and "ForestOverlay" in l and "[inactive]" not in l for l in q[i+1].lines)) for i in range(0,12,2)]
S.hold(r); c=[o[0]]+[b_ for a,b_ in zip(o,o[1:]) if a[1]!=b_[1]]+[o[-1]]; show("changes",c)
for t in (12.8,13.5,14.5,15.2): g.run(*S.stand(r,t)); show(t,len(flames(CK,what="EnemyFire")[1])); r.shot("cg%g"%t)
x.leave(r); pr=[]
for t in (12.8,13.5,14.5,15.2): small("cg%g"%t,"cg%g"%t,None,500); Image.open("C:/ForestCopies/s25-cg%g.jpg"%t).save(r.folder/("s-cg%g.jpg"%t)); pr.append("s-cg%g"%t)
sheet("gap",pr,2); Image.open(r.folder/"gap.jpg").save("C:/ForestCopies/s25-gap.jpg")

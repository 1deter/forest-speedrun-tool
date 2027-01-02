# T-2287 2: the creepy's four flames looked at, the run's picture beside the replay's just before, at and after the swap
W_,H_=1920,1080; S.show(r,SID); S.view(r,"FirstPerson"); pr=[]
for t in (13.1,13.4,13.8,14.175,14.7): S.played(r,t,1.5); r.shot("z%g"%t); show(t,[(v[1:5]) for v in flames(CK)[1]],[S.value(q) for q in g.run(*["get %s ParticleSystem.startSize"%v[0] for v in flames(CK)[1]],errors_ok=True)])
for t in (13.1,13.4,13.8,14.175,14.7): small("z%g"%t,"z%g"%t,(int(W_*.1),int(H_*.25),int(W_*.45),int(H_*.85)),400); Image.open("C:/ForestCopies/s25-z%g.jpg"%t).save(r.folder/("s-z%g.jpg"%t)); pr.append("s-z%g"%t)
sheet("zz",pr,3); Image.open(r.folder/"zz.jpg").save("C:/ForestCopies/s25-zz.jpg"); g.run(*S.stand(r,14.175)); fl=flames(CK)[1]; show([l[:130] for l in g.run("inspect %s"%fl[0][0])[0].lines][:20])
x.leave(r)

mk=S.show(r,"tst-slow"); S.view(r,"FirstPerson"); t=S.known(r,"tst-slow")["at"]["sapling-s0"]["t"]
g.run(*S.stand(r,t-2),"wait 2"); S.played(r,t,1.0); r.shot("play-sap"); S.played(r,t+0.3,1.0); r.shot("play-sap2"); S.over(r,mk)
g.run("tp 453 77 109.6 270","wait 4"); f=S.nearest(r,"CutBush2",14,"sapling"); show(f[:1]); h=f[0][0]
show([l[:140] for q in g.run("get %s CutBush2.MyCut"%h,"fields %s CutBush2"%h,errors_ok=True) for l in (q.lines or [q.error])][:25])
g.run(*S.before_it(f[0][1],4,10),"wait 1"); f=S.nearest(r,"CutBush2",14,"sapling")
was={l.strip().split()[0] for l in g.run("type Renderer 9 max=200",errors_ok=True)[0].lines}|{l.strip().split()[0] for l in g.run("type ParticleSystem 12 max=100",errors_ok=True)[0].lines}
g.run("call %s CutBush2.Hit 8"%f[0][0],"wait 0.1","set %s timeScale 0.02"%TM)
for k_,d_ in (("Renderer",9),("ParticleSystem",12),("Rigidbody",9)): show(k_,[l.strip()[:150] for l in g.run("type %s %d max=200"%(k_,d_),errors_ok=True)[0].lines if l.strip().split()[0] not in was][:14])
g.run("set %s timeScale 1"%TM)

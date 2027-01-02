g.run("restart tst-slow","wait 1",timeout=200); g.run("release all","tp 453 77 109.6 270","wait 4"); f=S.nearest(r,"CutBush2",14,"sapling"); h,a=f[0]
show([l[:160] for l in g.run("get %s CutBush2.MyCut"%h,"get %s CutBush2.sapling"%h,errors_ok=True)[0].lines]); g.run(*S.before_it(a,4,10),"wait 1"); h=S.nearest(r,"CutBush2",14,"sapling")[0][0]
KS=(("Renderer",9),("ParticleSystem",12),("Rigidbody",9)); rd=lambda: {k_:{l.strip().split()[0]:l.strip()[:170] for l in g.run("type %s %d max=250"%(k_,d_),errors_ok=True)[0].lines} for k_,d_ in KS}
was=rd(); g.run("call %s CutBush2.Hit 8"%h,"wait 0.1","set %s timeScale 0.02"%TM); now=rd()
for k_ in now: show(k_,[v for q,v in now[k_].items() if q not in was[k_]][:12])
r.shot("sap-live"); g.run("set %s timeScale 1"%TM)

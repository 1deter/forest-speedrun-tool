x.watch(r,A1); g.run("wait 1"); S.hold(r); g.run(*S.stand(r,TA["blue5"]))
def q_(p): return ln("get %s.%s"%(RC,p))[0][-110:]
n=q_("_sceneStage._run.Buildings.Count"); n2=q_("_sceneStage._run.Buildings.Length"); show("n",n,n2)
for i in range(4): show(i,[q_("_sceneStage._run.Buildings[%d].%s"%(i,f)) for f in ("Kind","P","T","Built")],"covered",q_("_sceneStage._covered[%d]"%i))
show([v[:140] for v in g.run("fields %s %s"%(e2e.PLUGIN,RC.split()[-1]+"._sceneStage._run.Buildings[1]"),errors_ok=True)[0].lines][:14], g.run("fields %s %s"%(e2e.PLUGIN,RC.split()[-1]+"._sceneStage._run.Buildings[1]"),errors_ok=True)[0].error)

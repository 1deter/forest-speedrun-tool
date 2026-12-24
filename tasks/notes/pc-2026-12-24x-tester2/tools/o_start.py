from ob import *
m0=t.log.mark(); open(D+"out/mark.txt","w").write(repr(m0)); t0=time.time(); el=lambda:"%4.0f s"%(time.time()-t0)
U=G.mod("upload"); R("set %s %s._attemptsOn.Value true"%(P,U),"set %s %s._enabled.Value true"%(P,U))
print(R("get static:ForestOverlay.Core.PracticePack Loaded")[0].lines)
e2e.to_title(t); R("newrun e2e-new-game Normal",timeout=100); print(t.log.wait(r"Run mode: attempt \d+ started.*",m0,60,"start").group(0),el(),flush=True)
R(probe("Stand",CX,CZ,0),"wait 1","set player PlayerStats.Health 100","shot s1")
sheet(["s1"],1); print(el())

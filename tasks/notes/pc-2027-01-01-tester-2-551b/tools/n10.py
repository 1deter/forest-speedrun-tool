t0=time.time(); sid="e2e-s9-throw551b"; out=S.known(r,sid); mk=S.show(r,sid); view(); A={k:v["t"] for k,v in out["at"].items()}; e=A["fire-lands"]
g.run(*S.stand(r,e+0.5)); hh=hs(); g.run(*S.stand(r,e-2)); g.run("call %s._clock.TogglePause"%RC); rows=poll(CK,9,0.5,hh); S.hold(r); show("played",*["\n  %s %s"%(a," ".join(w for w in v.split() if ":0/0F" not in w)) for a,v in rows])
pic("n10-fire"); show("errs",errs(mk)[:4],round(time.time()-t0))

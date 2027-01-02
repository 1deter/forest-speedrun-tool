x.watch(r,"e2e-r35-fight"); RC=S.runner(r); SN=RC+"._sounds"; BIGT=3e38
run_=[(9.14,13.18),(12.47,16.22),(15.64,16.82),(16.22,16.42),(16.95,17.43),(19.02,21.05),(21.88,22.08),(24.54,25.95),(24.57,24.94),(24.59,25.14),(24.75,24.94),(27.19,27.59),(28.67,30.28),(30.98,BIGT),(36.92,38.47),(38.37,38.47),(38.59,39.07),(39.74,40.91),(41.27,BIGT),(43.24,44.16)]
mk=r.mark(); g.run(*S.stand(r,8.0)); T=lambda: S.number(g.run("get %s._clock.T"%RC)[0]); a=T(); g.run("wait 0.4")
if abs(T()-a)<0.05: g.run("call %s._clock.TogglePause"%RC)
tab=[]; z=time.time(); still=0
while time.time()-z<75 and still<4:
    q=g.run(*(["get %s._clock.T"%RC,"get %s._on.Count"%SN,"get %s._played"%SN,"get %s._notPlayed"%SN,"wait 0.3"]*3),errors_ok=True,timeout=30)
    for j in range(0,15,5):
        t=S.number(q[j]); tab.append((round(t,1),int(S.value(q[j+1])),sum(u<=t<v for u,v in run_),int(S.value(q[j+2])),int(S.value(q[j+3]))))
    still=still+1 if tab[-1][0]==tab[-4 if len(tab)>3 else 0][0] and len(tab)>3 else 0
show("t, running on, due by the file, played, not played:",tab[::5],tab[-1]); show("readings",len(tab),"differ",[v for v in tab if v[1]!=v[2]][:12])
r.shot("c3-end"); x.leave(r); g.run("wait 1"); show([l[:200] for l in r.said(mk).splitlines() if "Replay sounds" in l],errs(mk)[:3])

x.watch(r,"e2e-r35-fight"); RC=S.runner(r); g.run(*S.stand(r,0.0)); SN=RC+"._sounds"
run_=[]; ix=int(g.get(SN.split(" ")[0] if 0 else SN.rsplit(" ",1)[0],SN.rsplit(" ",1)[1]+"._running.Count"))
for i in range(ix):
    k=S.value(g.run("get %s._running[%d]"%(SN,i))[0]); q=g.run("get %s._set.Sounds[%s].T"%(SN,k),"get %s._set.Sounds[%s].Until"%(SN,k),"get %s._set.Sounds[%s].Name"%(SN,k)); nm_=S.value(g.run("get %s._set.Names[%s]"%(SN,S.value(q[2])))[0]).strip('"'); run_.append((round(S.number(q[0]),2),round(S.number(q[1]),2),nm_.split("/")[-1]))
show("run on:",run_)
mk=r.mark(); g.run("call %s._clock.TogglePause"%RC); tab=[]; bad=0; z=time.time()
while time.time()-z<110:
    q=g.run(*(["get %s._clock.T"%RC,"get %s._on.Count"%SN,"get %s._played"%SN,"get %s._notPlayed"%SN,"get %s._clock.AtEnd"%RC,"wait 0.4"]*3),errors_ok=True,timeout=30)
    for j in range(0,18,6):
        t=S.number(q[j]); w_=sum(a<=t<b_ for a,b_,_ in run_); tab.append((round(t,1),int(S.value(q[j+1])),w_,int(S.value(q[j+2])),int(S.value(q[j+3]))))
    if S.value(q[16])=="True": break
show("t, running on, due by the file, played, not played:",tab[::6],tab[-2:]); show("readings",len(tab),"differ",[v for v in tab if v[1]!=v[2]][:12])
g.run("wait 0.5"); r.shot("c2-end"); x.leave(r); g.run("wait 1"); show([l[:200] for l in r.said(mk).splitlines() if "Replay sounds" in l],errs(mk)[:3],"emitters left",[q.lines[:2] if not q.error else q.error for q in g.run("find name=ForestOverlay_Sound",errors_ok=True)])

exec(open(str(e2e.ROOT/"tasks"/"notes"/"pc-2027-01-01-tester-2-2281b"/"tools"/"13.py"),encoding="utf-8").read().split("loaded(\"full-again\"")[0])
sk=skin(); v=[e for e in enemies(90) if e[0]!=sk]; show("lone",sk,v)
for h in [v[0][0],sk]: show(h,[(k,S.value(x_) if not x_.error else "E") for k,x_ in zip(("alreadyDying?","hitBlock","hitEventBlock","deathFromTrap","Health"),g.run(*["get %s EnemyHealth.%s"%(h,k) for k in ("alreadyDying","hitBlock","hitEventBlock","deathFromTrap","Health")],errors_ok=True))])
h=v[0][0]
for m_ in ("HitReal 5000","Die","Explosion -1"):
    q=g.run("call %s EnemyHealth.%s"%(h,m_),"wait 1","get %s EnemyHealth.Health"%h,errors_ok=True); show(m_,"|".join(q[0].lines)[-100:] or q[0].error,"Health",S.value(q[2]) if not q[2].error else q[2].error[:60])
    if q[2].error or (S.number(q[2]) or 0)<=0: break
g.run("wait 9"); pic("k7-dead"); world("9 s on"); 
s2("k7",None,shot=True); world("after the load"); s2("k7-again",60); world("end")

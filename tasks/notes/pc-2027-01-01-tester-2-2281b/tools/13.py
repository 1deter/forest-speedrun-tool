exec(open(str(e2e.ROOT/"tasks"/"notes"/"pc-2027-01-01-tester-2-2281b"/"tools"/"12.py"),encoding="utf-8").read().split("rouse(60); fa")[0])
def slay(h):
    for z in range(6):
        q=g.run("get %s EnemyHealth.Health"%h,"call %s EnemyHealth.Hit 5000"%h,"wait 0.7","get %s EnemyHealth.Health"%h,errors_ok=True); show("   hit",z,h,"Health",S.value(q[0]) if not q[0].error else q[0].error[:80],"->",S.value(q[3]) if not q[3].error else q[3].error[:60])
        if q[3].error or (S.number(q[3]) or 0)<=0: break
def skin(): # the lone one's handle: the member of the other spawner
    o=[l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "CaveSpawnerSkinny" in l][0]; p=nums(g.run("get %s spawnMutants.allMembers[0].transform.position"%o)[0]); return min(enemies(150),key=lambda e:e2e.dist(e[2],p))[0]
loaded("full-again",SV,CV,secs=0.3); g.run("wait 1"); world("fresh"); sk=skin(); v=[e for e in enemies(90) if e[0]!=sk][0]; show("lone one",sk,"victim",v); slay(v[0]); g.run("wait 9"); pic("k6-dead"); world("9 s dead")
s2("k6",None,shot=True); world("after the load"); s2("k6-again",60); world("end")

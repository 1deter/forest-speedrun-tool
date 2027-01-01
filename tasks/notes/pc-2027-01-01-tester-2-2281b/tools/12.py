exec(open(str(e2e.ROOT/"tasks"/"notes"/"pc-2027-01-01-tester-2-2281b"/"tools"/"10.py"),encoding="utf-8").read().split("world(\"before\")")[0])
SPH=lambda: [l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "mutantCaveSpawner " in l][0]
def family():
    """handles of the scripts of the ceiling spawner's members, nearest match by place"""
    q=g.run(*["get %s spawnMutants.allMembers[%d].transform.position"%(SPH(),i) for i in range(2)],errors_ok=True); es=enemies(150)
    return [min(es,key=lambda e: e2e.dist(e[2],nums(x_))) for x_ in q if not x_.error]
def slay(e):
    v=near_health(e[2])[1]
    for z in range(6):
        q=g.run("get %s EnemyHealth.Health"%v,"call %s EnemyHealth.Hit 5000"%v,"wait 0.7","get %s EnemyHealth.Health"%v,errors_ok=True); show("   hit",z,v,"Health",S.value(q[0]),"->",S.value(q[3]) if not q[3].error else q[3].error[:60])
        if q[3].error or (S.number(q[3]) or 0)<=0: break
rouse(60); fa=family(); show("ceiling family",fa); slay(fa[0]); g.run("wait 9"); pic("k5-dead"); world("9 s dead")
s2("k5",None,shot=True); world("after the load"); s2("k5-again",60); world("end")

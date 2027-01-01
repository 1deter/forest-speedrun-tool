exec(open(str(e2e.ROOT/"tasks"/"notes"/"pc-2027-01-01-tester-2-2281b"/"tools"/"13.py"),encoding="utf-8").read().split("loaded(\"full-again\"")[0])
def clean(tag,pick):
    sk=skin(); v=[e for e in enemies(90) if e[0]!=sk][pick]; show("==",tag,"lone one",sk,"victim of the two",v)
    for z in range(3):
        q=g.run("call %s EnemyHealth.HitReal 5000"%v[0],"wait 0.8","get %s EnemyHealth.Health"%v[0],errors_ok=True); show("   Health",S.value(q[2]) if not q[2].error else q[2].error[:50])
        if q[2].error or (S.number(q[2]) or 0)<=0: break
    g.run("wait 9"); pic(tag+"-dead"); world("9 s dead"); s2(tag,None,shot=True); world("after the load"); s2(tag+"-again",60); world("end")
loaded("full-k8",SV,CV,secs=0.3); g.run("wait 1"); world("fresh"); clean("k8",0)

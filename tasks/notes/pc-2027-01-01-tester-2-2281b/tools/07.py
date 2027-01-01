def near_health(p):
    o=[]
    for l in g.run("type EnemyHealth 90 max=14")[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if h and a: o.append((e2e.dist(tuple(float(v) for v in a.groups()),p),h.group(1),h.group(2)))
    return min(o)
AM=lambda: [S.value(x_) for x_ in g.run("get %s spawnMutants.amount_pale"%SPN(),"get %s spawnMutants.allMembers.Count"%SPN(),errors_ok=True)]
def kill(tag,which):
    fl=filed(SV,60,CV); show("==",tag,"amount_pale, members",AM()); es=enemies(90); mp=pair_up(es,fl); e=[x_ for x_ in es if mp.get(x_[0])==which][0]
    v=near_health(e[2]); b("call %s EnemyHealth.Hit 5000"%v[1]); g.run("wait 8"); pic(tag+"-dead"); show("   dead for 8 s: amount_pale, members",AM(),"bodies",[(h,n[-12:],[round(c,1) for c in p]) for h,n,p in enemies(150)])
    s2(tag,None,shot=True); show("   after the load: amount_pale, members",AM())
g.run("release all","restore %s-src"%SV,"wait 2",errors_ok=True,timeout=120)
kill("k1",2)

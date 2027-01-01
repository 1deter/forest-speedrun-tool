def near_health(p):
    o=[]
    for l in g.run("type EnemyHealth 90 max=14")[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l); a=S.PLACE.search(l)
        if h and a: o.append((e2e.dist(tuple(float(v) for v in a.groups()),p),h.group(1),h.group(2)))
    return min(o)
LOGX=r"\d+ of \d+ laid down.{0,230}|\d+ of \d+ cave families found.{0,160}|could not be made again.{0,120}|\d+ given back the number.{0,45}|\d+ not spawned|\d+ extra despawned|\d+ of \d+ placed|in place: done in \d+ ms"
def spawners():
    o=[]
    for l in g.run("type spawnMutants 60 max=8",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+(?: \(again\))?)",l)
        if not h: continue
        q=g.run(*["get %s %s"%(h.group(1),k) for k in ("GameObject.name","spawnMutants.amount_skinny_pale","spawnMutants.amount_pale","spawnMutants.allMembers.Count","spawnMutants.enabled")],errors_ok=True); o.append([(S.value(x_) or "").strip('"')[-38:] if not x_.error else "E" for x_ in q])
    return o
def caves(): return dict(zip(("numActiveSpawns","allCaveSpawns","updatingCaves"),[(S.value(x_) if not x_.error else x_.error[:50]) for x_ in g.run("get static:TheForest.Utils.Scene MutantControler.numActiveSpawns","get static:TheForest.Utils.Scene MutantControler.allCaveSpawns.Count","get static:TheForest.Utils.Scene MutantControler.updatingCaves",errors_ok=True)]))
def world(tag): show("  ",tag,"[name, skinny, pale, members, enabled]",spawners(),caves(),"bodies",[(h,n[-10:],[round(c,1) for c in p]) for h,n,p in enemies(150)])
def skin():
    o=[l.split()[0] for l in g.run("type spawnMutants 60 max=8")[0].lines if "CaveSpawnerSkinny" in l]; o=[h for h in o if (S.value(g.run("get %s spawnMutants.amount_skinny_pale"%h)[0]) or "0")!="0"][0]; p=nums(g.run("get %s spawnMutants.allMembers[0].transform.position"%o)[0]); return min(enemies(150),key=lambda e:e2e.dist(e[2],p))[0]
def slay(h):
    for z in range(5):
        q=g.run("call %s EnemyHealth.HitReal 5000"%h,"wait 0.8","get %s EnemyHealth.Health"%h,errors_ok=True)
        if q[2].error or (S.number(q[2]) or 0)<=0: break
    show("   hit",z+1,"times:",h,"Health",S.value(q[2]) if not q[2].error else q[2].error[:50])
def members():
    """each spawner's members against the file's places: [spawner, [(metres off the nearest place, place, state)]]"""
    fl=filed(SV,60,CV); o=[]; es=enemies(150); st={h:s_ for (h,n,p),(n_,s_,t_,p_) in zip(es,quick(es))}
    for l in g.run("type spawnMutants 60 max=8",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s",l)
        if not h: continue
        c=int(S.number(g.run("get %s spawnMutants.allMembers.Count"%h.group(1),errors_ok=True)[0]) or 0); m_=[]
        for q in g.run(*["get %s spawnMutants.allMembers[%d].transform.position"%(h.group(1),i) for i in range(c)],errors_ok=True) if c else []:
            if q.error: m_.append("gone"); continue
            p=nums(q); d=[e2e.dist(p,f_[0]) for f_ in fl]; k=min(range(len(d)),key=lambda i:d[i]); e=min(es,key=lambda e:e2e.dist(e[2],p)) if es else None; m_.append("place %d, %.1f m, %s"%(k,d[k],st.get(e[0]) if e else None))
        o.append((l.split("  ")[1][-32:],m_))
    return o
def ql(tag,shot=False,sec=3):
    mk=r.mark(); g.run("release all","restore %s-src"%SV,"wait %g"%sec,errors_ok=True,timeout=300); world(tag+" %g s after"%sec); show("   members",members()); pic(tag) if shot else None
    show("   log",re.findall(LOGX,r.said(mk)),errs(mk)[:3])
def kinds():
    es=enemies(150); q=g.run(*["get %s mutantAI.maleSkinny"%h for h,n,p in es],errors_ok=True) if es else []; show("   kinds",[("skinny" if S.value(x_)=="True" else "not skinny",[round(c,1) for c in e[2]]) for e,x_ in zip(es,q)])

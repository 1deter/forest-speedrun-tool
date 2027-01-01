SPN=lambda: [l.split()[0] for l in g.run("type spawnMutants 60 max=6")[0].lines if "mutantCaveSpawner " in l][0]
LOGX=r"\d+ of \d+ laid down.{0,230}|\d+ given back the number.{0,45}|\d+ not spawned|\d+ of \d+ placed|in place: done in \d+ ms"
def st8(hs,mp,fl):
    """each body: metres and degrees off its captured place and turn, its sleeping FSM's state"""
    ix={h:fsm(h,"action_sleepingFSM") for h in hs}; q=g.run("get %s time"%UT,"get %s PlacedTime"%SP,*[l for h in hs for l in ("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h,"get %s PlayMakerFSM[%s].ActiveStateName"%(h,ix[h]))],errors_ok=True); o=[]
    for i,h in enumerate(hs):
        a,t_,s_=q[2+3*i:5+3*i]
        if a.error or h not in mp: o.append("%s gone/extra"%h); continue
        c=fl[mp[h]]; o.append("%s%d %.1fm %.0f %s"%("s" if c[2] else "a",mp[h],e2e.dist(nums(a),c[0]),turn(nums(t_)[1],c[1]),"Z" if (S.value(s_) or "").strip('"')=="sleeping" else "up"))
    return "%.1f s: "%(S.number(q[0])-S.number(q[1]))+" | ".join(o)
def amounts():
    o=[]
    for l in g.run("type spawnMutants 60 max=6",errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(\S+)",l)
        if h: q=g.run(*["get %s spawnMutants.%s"%(h.group(1),k) for k in ("amount_skinny_pale","amount_pale","allMembers.Count")],errors_ok=True); o.append((h.group(2)[-12:],[S.value(x_) if not x_.error else "E" for x_ in q]))
    return o
def rouse(to):
    """a noise, 3 s, and those that are awake then turned to `to`"""
    es=enemies(150); g.run(*["call %s PlayMakerFSM[2].SendEvent toNoise"%h for h,n,p in es],"wait 3",errors_ok=True); v=quick(es); up=[e[0] for e,x_ in zip(es,v) if x_[1]!="sleeping"]
    g.run(*["set %s Transform.eulerAngles 0,%d,0"%(h,to) for h in up],errors_ok=True); show("  roused",len(es),"awake and turned to",to,len(up),"spawners skinny, pale, members",amounts())
def s1(tag,to,shot=False):
    fl=filed(SV,60,CV); rouse(to); mk=r.mark(); g.run("release all","select "+SV); g.run("restart "+SV,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 1")
    es=enemies(90); mp=pair_up(es,fl); hs=[e[0] for e in es]; show("==",tag,"bodies",len(hs),"WAIT",st8(hs,mp,fl)); pic(tag+"-wait") if shot else None
    g.run("axis Vertical -1 0.1","wait 0.9"); show("   +1",st8(hs,mp,fl)); g.run("wait 2.5"); show("   +3.5",st8(hs,mp,fl)); g.run("wait 2.5"); show("   +6",st8(hs,mp,fl)); pic(tag+"-6s") if shot else None
    show("   log",re.findall(LOGX,r.said(mk)),errs(mk)[:3])
def s2(tag,to,noise=0,shot=False):
    """a Quick load with no wait, read from 0.3 s on; `noise`: sent that many s after the load, then read on"""
    fl=filed(SV,60,CV); rouse(to) if to is not None else None; mk=r.mark(); g.run("release all","restore %s-src"%SV,"wait 0.25",errors_ok=True,timeout=300)
    es=enemies(150); mp=pair_up(es,fl); hs=[e[0] for e in es]; show("==",tag,"bodies",len(hs),"of",len(fl)); show("  ",st8(hs,mp,fl))
    for w in ((0.1,0.4,1) if noise else (0.1,0.3,0.7,2,2.3)): g.run("wait %g"%w); show("  ",st8(hs,mp,fl))
    if noise:
        g.run("wait %g"%max(0.1,noise-2)); es2=[h for h in hs]; show("   noise now"); g.run(*["call %s PlayMakerFSM[2].SendEvent toNoise"%h for h in es2],errors_ok=True)
        for w in (0.3,0.4,0.5,0.7,1,1,1.5,2): g.run("wait %g"%w); show("  ",st8(hs,mp,fl))
    pic(tag) if shot else None; show("   log",re.findall(LOGX,r.said(mk)),errs(mk)[:3]); return hs,mp

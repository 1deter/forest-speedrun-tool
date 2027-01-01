C5=r.shared("05_clock_start"); SID="e2e-t2279-sleep"; SP="static:ForestOverlay.Game.EnemyKeeper"
def turn(a,b_): return abs((a-b_+180)%360-180)
def quick(hs):
    """sleeping state, brain-less: [(name, state, base turn, place)] of handles, in one go"""
    for h,n,p in hs: fsm(h,"action_sleepingFSM")
    q=g.run(*[l for h,n,p in hs for l in ("get %s PlayMakerFSM[%s].ActiveStateName"%(h,fsm(h,"action_sleepingFSM")),"get %s Transform.eulerAngles"%h,"get %s Transform.position"%h)],errors_ok=True) if hs else []
    return [(hs[i][1].replace("mutant_","")[:10],(S.value(q[3*i]) or "?").strip('"'),(nums(q[3*i+1])+[0,0])[1],nums(q[3*i+2])) for i in range(len(hs))]
def notes(a): return [l[-330:] for l in a.splitlines() if re.search(r"asleep on|woken as|turned as|laid down|not spawned",l) and "Bridge #" not in l]
def go(sid,tag,poke=None,picw=False,picr=False,wait=2.5,move=("axis Vertical -1 0.3",),after=5,m=60):
    """one RESTART: the wait, the first move, `after` s of run. `poke`: [(handle, index)] sent toNoise about 0.3 s after the placement"""
    mk=r.mark(); g.run("release all","select "+sid,timeout=60)
    if poke:   # whoever lies there after the placement, listed first: the bodies may be others than before
        T_=["get %s time"%UT,"get %s PlacedTime"%SP]
        a_=g.run("restart "+sid,"type mutantScriptSetup %d max=14"%poke,timeout=300)[1]; hs=[(m_.group(1),0) for m_ in (re.match(r"\s*(#-?\d+)\s+\S+",l) for l in a_.lines) if m_]
        q=g.run(*(T_+["wait 0.01"]+["call %s PlayMakerFSM[2].SendEvent toNoise"%h for h,n in hs]+T_+["wait 0.06"]+["get %s PlayMakerFSM[2].ActiveStateName"%h for h,n in hs]+["get %s PlayMakerFSM[2].FsmName"%h for h,n in hs]),errors_ok=True,timeout=300); k=len(hs); ts=[S.number(q[i]) for i in (0,1,3+k,4+k)]
        show("   toNoise to",k,"from %.2f to %.2f s after the placement"%(ts[0]-ts[1],ts[2]-ts[3]),"then",[(S.value(z) or str(z.error)).strip('"') for z in q[6+k:6+2*k]],"fsm",set(S.value(z) for z in q[6+2*k:]),"errors",sum(1 for z in q if z.error))
    else: g.run("restart "+sid,timeout=300)
    r.until("wait",lambda: f.holding(g),60); g.run("wait %g"%wait); w_=quick(enemies(m)); sc=g.get(UT,"timeScale")[:3]
    if picw: pic(tag+"-wait")
    show(tag,"scale",sc,"| wait",[(n,s_,round(t)) for n,s_,t,p in w_])
    g.run(*move,"wait %g"%after); v=quick(enemies(m))
    if picr: pic(tag+"-run")
    show("   run",[(n,s_,round(t)) for n,s_,t,p in v]); show("   log",notes(r.said(mk)),errs(mk)[:3]); return w_,v

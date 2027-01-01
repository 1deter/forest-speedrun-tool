SV="e2e-t2280-cave"; CV=(-553.0,-2.6,844.0)
def full(hs):
    q=g.run(*[l for h,n,p in hs for l in ("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h,"get %s Transform.parent.eulerAngles"%h,"get %s PlayMakerFSM[%s].ActiveStateName"%(h,fsm(h,"action_sleepingFSM")),"call %s Animator.GetBool sleepBOOL"%h)],errors_ok=True); o=[]
    for i,(h,n,p) in enumerate(hs): w=q[5*i:5*i+5]; o.append((nums(w[0]),[round(c) for c in nums(w[1])],[round(c) for c in nums(w[2])],(S.value(w[3]) or "?").strip('"'),str(w[4].lines)[-7:-2].strip()))
    return o
def cave(tag,how="restart",late=(2,8)):
    """against the file: metres, `_BASE`'s turn, asleep or awake; each body once"""
    mk=r.mark(); fl=filed(SV,60,CV); g.run("release all","select "+SV) if how=="restart" else None
    g.run("restart "+SV if how=="restart" else "restore %s-src%s"%(SV," load" if how=="full" else ""),timeout=300)
    if how=="restart": r.until("wait",lambda: f.holding(g),60)
    g.run("wait 2")
    def see(w_):
        left=full(enemies(90)); o=[]
        for p_,t_,s_ in fl:
            if not left: o.append("MISSING"); continue
            v=min(left,key=lambda x_:e2e.dist(x_[0],p_)); left.remove(v); o.append("%s: %.1f m, turn %s off, base %s root %s, %s, lies %s"%("asleep" if s_ else "awake",e2e.dist(v[0],p_),"%.0f"%turn(v[1][1],t_) if t_ is not None else "-",v[1],v[2],v[3],v[4]))
        show("   ",tag,w_,o,"more",len(left))
    if how=="full":
        t0=time.time(); r.until("there",lambda: len(enemies(90))>=len(fl),40); show("    all there %.0f s after the 2 s"%(time.time()-t0)); g.run("wait 1")
    see("wait" if how=="restart" else "2 s"); pic(tag)
    if how=="restart":
        g.run("axis Vertical -1 0.1")
        for l_ in late: g.run("wait %g"%l_); see("+%g s"%l_)
    a=r.said(mk); show("   log",[l[-210:] for l in a.splitlines() if re.search(r"moved off their|off their captured|asleep on|woken as|turned as|not spawned",l) and "Bridge #" not in l],errs(mk)[:3])

def upset():
    """each one of the cave sent a noise and turned to 250 degrees before a RESTART; printed as they are then"""
    es=enemies(90); g.run(*["call %s PlayMakerFSM[2].SendEvent toNoise"%h for h,n,p in es],"wait 3",*["set %s Transform.eulerAngles 0,250,0"%h for h,n,p in es],errors_ok=True); show("    upset",full(enemies(90)),"handles",[h for h,n,p in es])

def ql(sid,tag,full=False,pics=False,late=4):
    """a load with no wait: every body twice as soon as it is done, with the seconds after the placement, then `late` s on"""
    mk=r.mark(); g.run("release all","restore %s-src%s"%(sid," load" if full else ""),"wait 0.3",timeout=300); show(tag)
    fl=filed(sid)
    def once(w):
        hs=[(m_.group(1),0) for m_ in (re.match(r"\s*(#-?\d+)\s+\S+",l) for l in g.run("type mutantScriptSetup 90 max=20")[0].lines if "inactive" not in l) if m_]
        q=g.run("get %s time"%UT,"get %s PlacedTime"%SP,*[l for h,n in hs for l in ("get %s Transform.eulerAngles"%h,"get %s Transform.position"%h,"get %s PlayMakerFSM[2].ActiveStateName"%h)],errors_ok=True)
        bs=[(nums(q[2+3*i+1]),nums(q[2+3*i])[1],(S.value(q[4+3*i]) or "?").strip('"')) for i in range(len(hs)) if not q[2+3*i].error]; o=[]
        for p_,t_,s_ in fl:
            b_=min(bs,key=lambda v:e2e.dist(v[0],p_)) if bs else None
            o.append((("asleep " if s_ else "awake ")+("%.0f"%turn(b_[1],t_) if t_ is not None else "-"),round(e2e.dist(b_[0],p_),1),b_[2]) if b_ else "none")
        show("   %s, %.2f s after: deg, m, state"%(w,S.number(q[0])-S.number(q[1])),o,"bodies",len(bs))
    once("1st"); once("2nd"); pic(tag+"-early") if pics else None; g.run("wait %g"%late); once("later"); pic(tag+"-late") if pics else None
    a=r.said(mk); show("   log",re.findall(r"in place: done in \d+ ms",a),re.findall(r"\d+ turned as captured|\d+ not spawned|\d+ of \d+ asleep|\d+ woken.*?time\(s\)",a),errs(mk)[:3])

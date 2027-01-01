def froz(sid,tag,at=0.5,full=False,pics=True,late=(2,3)):
    """a load with no wait; the world is stopped by hand `at` s after the placement, every body read, then it runs on"""
    mk=r.mark(); q=g.run("release all","restore %s-src%s"%(sid," load" if full else ""),"wait %g"%at,"set %s timeScale 0"%UT,"get %s time"%UT,"get %s PlacedTime"%SP,timeout=300); show(tag,"stopped %.2f s after the placement"%(S.number(q[4])-S.number(q[5])))
    try: g.run("wait 0.3",errors_ok=True); against(sid,tag); pic(tag+"-stopped") if pics else None
    finally: g.run("set %s timeScale 1"%UT)
    for w in late:
        g.run("wait %g"%w); show("   +%g s"%w,[(n[:3],x_,round(t),[round(c,1) for c in (p[0],p[2])]) for n,x_,t,p in quick(enemies(70))])
    pic(tag+"-late") if pics else None; a=r.said(mk); show("   log",re.findall(r"in place: done in \d+ ms",a),re.findall(r"\d+ turned as captured|\d+ not spawned|\d+ of \d+ asleep|\d+ woken.*?time\(s\)",a),errs(mk)[:3])

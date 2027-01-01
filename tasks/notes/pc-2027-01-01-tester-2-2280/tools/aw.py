SA="e2e-t2278-awake"; SC="e2e-t2278-calm"
def filed(sid,near=60,at=(545,55,-13)):
    """[(place, turn or None, asleep)] the state holds"""
    d=(e2e.CONFIG/"savestates"/"segments"/(sid+".fosave")).read_bytes().decode("utf-8","replace").split("\n")[:60]; o=[]
    tu=dict(x_.split("=") for x_ in [l for l in d if l.startswith("turns")][0].split(" = ")[1].strip().split(";"))
    for i,e in enumerate([l for l in d if l.startswith("enemies")][0][10:].split(";")):
        p_=[float(v) for v in e.split("@")[1].split("/")[0].split(",")]
        if e2e.dist(p_,at)<near: o.append((p_,float(tu[str(i)]) if str(i) in tu else None,e.strip().endswith("/s")))
    return o
def against(sid,tag):
    """each captured one against the body nearest to its place, each body once: degrees and metres off"""
    w_=quick(enemies(70)); o=[]; left=list(w_)
    for p_,t_,s_ in filed(sid):
        if not left: o.append("none"); continue
        q=min(left,key=lambda v:e2e.dist(v[3],p_)); left.remove(q); o.append(("asleep" if s_ else "%.0f deg"%turn(q[2],t_) if t_ is not None else "-",round(e2e.dist(q[3],p_),1),q[1]))
    show(tag,"off the file:",o,"more bodies",len(left)); return w_
def wt(sid,tag,secs=(2,3,5),pics=True,before=None):
    mk=r.mark(); g.run("release all","select "+sid,*(before or []),timeout=300); g.run("restart "+sid,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 2"); against(sid,tag+" wait"); pic(tag+"-wait") if pics else None
    g.run("axis Vertical -1 0.1")
    for s_ in secs:
        g.run("wait %g"%s_); v=quick(enemies(70)); pic("%s-run%d"%(tag,s_)) if pics else None; show("   +%g s"%s_,[(n[:3],round(t),[round(c,1) for c in (p[0],p[2])]) for n,x_,t,p in v])
    show("   log",re.findall(r"\d+ turned as captured|\d+ not spawned|\d+ of \d+ asleep",r.said(mk)),errs(mk)[:3])

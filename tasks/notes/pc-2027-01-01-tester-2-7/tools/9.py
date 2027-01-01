# T-1179: a spot 15 m from cannibals with its state, the wait, 15 s later, a real W
c10=r.shared("10_enemies_deaths"); c5=r.shared("05_clock_start"); f=c5.first(r); L="static:TheForest.Utils.Scene MutantControler.activeCannibals"
def men(near=70):
    n=c10.families(r)[0]; hs=[m_.group(0) for m_ in (re.search(r"#-?\d+"," ".join(b.lines)) for b in g.run(*["get %s[%d]"%(L,i) for i in range(n)],errors_ok=True)) if m_]; o=[]; me=c10.here(r)
    for h,b in zip(hs,g.run(*["get %s Transform.position"%h for h in hs],errors_ok=True)):
        p=nums(b); d=e2e.dist(p,me) if len(p)==3 else 999
        if d<near: o.append((round(d,1),h,p))
    return sorted(o)
def facts(h): return [b.lines[0][-60:].strip() if b.lines and not b.error else None for b in g.run("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h,"get %s GameObject.activeInHierarchy"%h,errors_ok=True)]
r.cheats(GodMode=True,NoEnemies=False)
a=[]
for i in range(6):
    w_=men(5000)
    if not w_: break
    p=w_[0][2]; g.run("tp %.1f %.1f %.1f 180"%(p[0],p[1]+3,p[2]+15),"wait 1.2"); a=men(45); show("try",i,w_[0],[u[0] for u in a])
    if len(a)>=2: break
at=c10.here(r); show("he stands",at)
if a: c5.make_state(r,"e2e-7-camp",at); mk=r.mark(); show("after the capture",[(u[0]) for u in men()][:8]); g.run("tp %.1f %.1f %.1f 180"%(at[0],at[1]+1,at[2]+20),"wait 1","restart e2e-7-camp",timeout=240); r.until("the world's stop",lambda: f.where(g)[3]==0,12); g.run("wait 0.4")
if a:
    m0=men(); q=[h[1] for h in m0[:8]]; r.shot("wait0"); f0=[facts(h) for h in q]; time.sleep(15); f1=[facts(h) for h in q]; r.shot("wait15"); m1=men()
    show("waits",f.holding(g),"count",len(m0),len(m1),"the same over 15 s",f0==f1,[h[0] for h in m0],[h[0] for h in m1]); show(f0[:3]); show([l[-190:] for l in r.said(mk).splitlines() if "waits with you" in l or "sleep" in l.lower()][:6])
    r.real("key",0,"11",0.8); s_=f.where(g)[3]; g.run("wait 1.5"); f2=[facts(h) for h in q]; r.shot("moves"); show("after W: scale",s_,"changed",sum(u!=v for u,v in zip(f1,f2)),"of",len(q),"clock",f.number(g.run("get "+f.path(g,"_timer.Run.Recorder.Elapsed"))[0])); show(errs(mk))

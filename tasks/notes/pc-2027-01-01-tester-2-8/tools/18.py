# T-1179 with sleepers: cannibals of the world put to sleep where they stand (sleepPos, switchToSleep), captured, the wait, 15 s later, a real W
r.step="18"
c10=r.shared("10_enemies_deaths"); c5=r.shared("05_clock_start"); f=c5.first(r); L="static:TheForest.Utils.Scene MutantControler.activeCannibals"
def men(near=70):
    n=c10.families(r)[0]; hs=[m_.group(0) for m_ in (re.search(r"#-?\d+"," ".join(b.lines)) for b in g.run(*["get %s[%d]"%(L,i) for i in range(n)],errors_ok=True)) if m_]; o=[]; me=c10.here(r)
    for h,b in zip(hs,g.run(*["get %s Transform.position"%h for h in hs],errors_ok=True)):
        p=nums(b); d=e2e.dist(p,me) if len(p)==3 else 999
        if d<near: o.append((round(d,1),h,p))
    return sorted(o)
def facts(h): return [b.lines[0][-60:].strip() if b.lines and not b.error else None for b in g.run("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h,"get %s GameObject.activeInHierarchy"%h,errors_ok=True)]
def base(h):
    m_=re.search(r"#-?\d+"," ".join(g.run("get %s mutantTypeSetup.setup.gameObject"%h,errors_ok=True)[0].lines)); return m_ and m_.group(0)
def state(h): 
    b_=base(h); return b_ and " ".join(g.run("get %s mutantScriptSetup.pmSleep.ActiveStateName"%b_,errors_ok=True)[0].lines)[-40:]
BB.clean(r); r.cheats(GodMode=True,NoEnemies=False); c35=r.shared("35_fights")
def men(near=60): return sorted((d_,h_,nums(g.run("get %s Transform.position"%h_)[0])) for h_,d_ in c5.cannibals(g) if d_<near)
[c35.call(r,"male",18+3*i) for i in range(3)]; g.run("wait 1.5"); a=men(); show("made",[(u[0]) for u in a])
for d,h,p in a[:4]:
    b_=base(h); show(h,"base",b_,"sleep",state(h),[q.error or q.lines[:1] for q in g.run("set %s mutantScriptSetup.pmSleep.FsmVariables.Vector3Variables[1].Value %.2f,%.2f,%.2f"%((b_,)+tuple(p)),"call %s mutantFollowerFunctions.switchToSleep"%h,errors_ok=True)])
g.run("wait 8"); show("8 s later",[(round(u[0]),state(u[1])) for u in men(60)])
r.shot("sleepers")

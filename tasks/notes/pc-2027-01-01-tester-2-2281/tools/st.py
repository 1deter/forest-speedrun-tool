CN="set static:Cheats NoEnemies false"
def places(sid,near,at): return filed(sid,near,at)
def pair_up(hs,fl):
    """{handle: index of the file's place}, nearest first, each once"""
    c=sorted((e2e.dist(p,q[0]),h,i) for h,n,p in hs for i,q in enumerate(fl)); o={}
    for d,h,i in c:
        if h not in o and i not in o.values(): o[h]=i
    return o
def line(v,hs,mp,fl):
    o=[]
    for i,h in enumerate(hs):
        if h not in mp: continue
        a,b_=v[2*i],v[2*i+1]; c=fl[mp[h]]
        o.append("gone" if a.error or b_.error else "%s%d %.1fm %s"%("s" if c[2] else "a",mp[h],e2e.dist(nums(a),c[0]),"%.0f"%turn(nums(b_)[1],c[1]) if c[1] is not None else "-"))
    return " | ".join(o)
def trial(tag,sid,at,near=60,how="restart",mp=None,up=True,secs=6,n=16,gap=0.1,shot=True):
    """upset, load, each body off its captured place (m) and turn (degrees) from the placement on; in the wait; after the first move, jumps looked for"""
    fl=places(sid,near,at); mk=r.mark()
    if up: upset()
    hs=list(mp) if mp else [h for h,n_,p in enemies(90)]; rd=lambda hs: [l for h in hs for l in ("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h)]
    T_=["get %s time"%UT,"get %s PlacedTime"%SP,"get %s timeScale"%UT]
    first=["restart "+sid] if how=="restart" else ["restore %s-src%s"%(sid," load" if how=="full" else "")]
    g.run("release all","select "+sid); new=mp is None
    if new: L=g.run(*first,"type mutantScriptSetup 90 max=14",errors_ok=True,timeout=300)[1]; hs=[m_.group(1) for m_ in (re.match(r"\s*(#-?\d+)\s+\S+",l) for l in L.lines) if m_]; first=[]
    one=T_+rd(hs)+["wait %g"%gap]; k=len(one); w=g.run(*first,*(one*n),errors_ok=True,timeout=300)[len(first):]
    if new: mp=pair_up([(h,"",nums(w[3+2*i])) for i,h in enumerate(hs) if not w[3+2*i].error],fl)
    show("==",tag,how,"bodies",len(hs),"file",[("asleep" if s_ else "awake",round(t_) if t_ is not None else None) for p_,t_,s_ in fl])
    for j in range(n):
        v=w[k*j:k*j+k]; show("  %.2f s x%s"%(S.number(v[0])-S.number(v[1]),str(S.value(v[2]))[:3]),line(v[3:],hs,mp,fl))
    if how=="restart":
        r.until("wait",lambda: f.holding(g),60); g.run("wait 2"); v=g.run(*T_,*rd(hs),errors_ok=True); show("  IN THE WAIT holding",f.holding(g),"scale",S.value(v[2]),line(v[3:],hs,mp,fl)); show("   full",full([(h,"",(0,0,0)) for h in hs]))
        pic(tag+"-wait") if shot else None; g.run("axis Vertical -1 0.1")
    last={}; o=[]; jump=[]
    for z in range(int(secs/0.2/10)):
        w=g.run(*((["get %s time"%UT]+rd(hs)+["wait 0.2"])*10),errors_ok=True,timeout=60); k=2+2*len(hs)
        for j in range(10):
            v=w[k*j:k*j+k]; t=S.number(v[0])
            for i,h in enumerate(hs):
                if v[1+2*i].error: continue
                p=nums(v[1+2*i])
                if h in last and e2e.dist(p,last[h][1])>max(2.5,12*(t-last[h][0])): jump.append((h[-4:],round(t-last[h][0],2),"%.1f m"%e2e.dist(p,last[h][1])))
                last[h]=(t,p)
            if j in (0,5): o.append(line(v[1:],hs,mp,fl))
    show("  after:"); [show("   ",x_) for x_ in o]; show("  jumps",jump); pic(tag+"-after") if shot else None
    a=r.said(mk); show("   log",[l[-300:] for l in a.splitlines() if re.search(r"moved off their|off their captured|asleep on|woken as|turned as|laid down|not spawned|hung",l) and "Bridge #" not in l],re.findall(r"in place: done in \d+ ms",a),errs(mk)[:4]); return mp
def filed(sid,near=60,at=(545,55,-13)):
    """[(place, turn or None, asleep)]: awake ones' turns from `turns`, sleepers' from `sleepers`"""
    d=(e2e.CONFIG/"savestates"/"segments"/(sid+".fosave")).read_bytes().decode("utf-8","replace").split("\n")[:80]; o=[]; tu={}
    for key in ("turns = ","sleepers = "):
        for l in d:
            if l.startswith(key):
                tu.update((x_.split("=")[0].strip(),float(x_.split("=")[1].split("/")[0])) for x_ in l[len(key):].strip().split(";") if "=" in x_)
    for i,e in enumerate([l for l in d if l.startswith("enemies")][0].split(" = ",1)[1].split(";")):
        p_=[float(v) for v in e.split("@")[1].split("/")[0].split(",")]
        if e2e.dist(p_,at)<near: o.append((p_,tu.get(str(i)),e.strip().endswith("/s")))
    return o

def fine(tag,sid,at,mp,how="restart",n=9):
    """a RESTART or Quick load after an upset, the sleepers' and awake ones' turn with their sleeping FSM's state and the walk FSM's, every 0.1 s"""
    fl=filed(sid,60,at); upset(); hs=list(mp); ix={h:fsm(h,"action_sleepingFSM") for h in hs}; mk=r.mark()
    one=["get %s time"%UT,"get %s PlacedTime"%SP]+[l for h in hs for l in ("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h,"get %s PlayMakerFSM[%s].ActiveStateName"%(h,ix[h]),"get %s PlayMakerFSM[2].ActiveStateName"%h)]+["wait 0.07"]; k=len(one)
    w=g.run("release all","select "+sid,"restart "+sid if how=="restart" else "restore %s-src"%sid,*(one*n),errors_ok=True,timeout=300)[3:]; show("==",tag,how)
    for j in range(n):
        v=w[k*j:k*j+k]; o=[]
        for i,h in enumerate(hs):
            q=v[2+4*i:6+4*i]; c=fl[mp[h]]; o.append("gone" if q[0].error else "%s%d %.1fm %.0f %s/%s"%("s" if c[2] else "a",mp[h],e2e.dist(nums(q[0]),c[0]),turn(nums(q[1])[1],c[1]),(S.value(q[2]) or "?").strip('"')[:12],(S.value(q[3]) or "?").strip('"')[:14]))
        show("  %.2f"%(S.number(v[0])-S.number(v[1]))," | ".join(o))
    if how=="restart": r.until("wait",lambda: f.holding(g),60)
    v=g.run(*[l for h in hs for l in ("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h)],errors_ok=True); show("  WAIT" if how=="restart" else "  then",line(v,hs,mp,fl))
    if how=="restart": g.run("axis Vertical -1 0.1")
    g.run("wait 2"); show("  log",re.findall(r"\d+ of \d+ laid down.{0,90}|\d+ woken as they were placed.{0,60}|\d+ turned as captured",r.said(mk)),errs(mk)[:3])
UP=60
def upset():
    es=enemies(90); g.run(*["call %s PlayMakerFSM[2].SendEvent toNoise"%h for h,n,p in es],"wait 3",*["set %s Transform.eulerAngles 0,%d,0"%(h,UP) for h,n,p in es],errors_ok=True); q=full(enemies(90)); show("    upset to",UP,[(x_[0],x_[1][1]) for x_ in q])
def loaded(tag,sid,at,how="full",near=60,secs=1.6,fight=True):
    """a load with no wait whose bodies may be new: PlacedTime watched, the bodies near him listed right after it, then read by handle"""
    fl=filed(sid,near,at); mk=r.mark(); was=S.number(g.run("get %s PlacedTime"%SP)[0])
    g.run("release all","restore %s-src%s"%(sid," load" if how=="full" else ""),errors_ok=True,timeout=300); end=time.time()+40; hs=[]
    while time.time()<end:
        q=g.run("get %s time"%UT,"get %s PlacedTime"%SP,"type mutantScriptSetup %d max=14"%(near+30),errors_ok=True)
        if q[1].error or S.number(q[1])==was: continue
        hs=[m_.group(1) for m_ in (re.match(r"\s*(#-?\d+)\s+\S+",l) for l in q[2].lines) if m_]
        if len(hs)>=len(fl): break
    if not hs: show(tag,"no bodies"); return
    one=["get %s time"%UT,"get %s PlacedTime"%SP]+[l for h in hs for l in ("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h)]; k=len(one)+1
    w=g.run(*((one+["wait 0.1"])*int(secs/0.13)),errors_ok=True,timeout=60); mp=pair_up([(h,"",nums(w[2+2*i])) for i,h in enumerate(hs) if not w[2+2*i].error],fl)
    show("==",tag,how,"bodies",len(hs),"paired",len(mp),"of",len(fl))
    for j in range(len(w)//k): v=w[k*j:k*j+k]; show("  %.2f"%(S.number(v[0])-S.number(v[1])),line(v[2:],hs,mp,fl))
    a=r.said(mk); show("  log",[l[-260:] for l in a.splitlines() if "moved off their" in l and "Bridge #" not in l],re.findall(r"\d+ of \d+ laid down.{0,90}|\d+ woken as they were placed.{0,60}|\d+ turned as captured|\d+ not spawned",a),errs(mk)[:3]); return hs,mp
def surf(tag,sid,at,secs=4,near=60):
    """a RESTART that waits, on the surface: the bodies near him in the wait against the file, then followed by handle"""
    fl=filed(sid,near,at); mk=r.mark(); g.run("release all","select "+sid); g.run("restart "+sid,timeout=300); r.until("wait",lambda: f.holding(g),60); g.run("wait 1")
    es=enemies(near+30); hs=[e[0] for e in es]; mp=pair_up(es,fl); one=[l for h in hs for l in ("get %s Transform.position"%h,"get %s Transform.eulerAngles"%h)]
    show("==",tag,"scale",g.get(UT,"timeScale")[:3],"bodies",len(hs),"paired",len(mp),"of",len(fl)); show("  WAIT",line(g.run(*one,errors_ok=True),hs,mp,fl)); pic(tag+"-wait"); g.run("axis Vertical -1 0.1")
    k=len(one)+1; w=g.run(*((one+["wait 0.4"])*int(secs/0.45)),errors_ok=True,timeout=60)
    for j in range(len(w)//k): show("  +%.1f"%(0.45*j),line(w[k*j:],hs,mp,fl))
    pic(tag+"-after"); a=r.said(mk); show("  log",re.findall(r"\d+ of \d+ cannibal\(s\) were moved off.{0,110}|\d+ of \d+ laid down.{0,90}|\d+ woken as they were placed.{0,60}|\d+ turned as captured|\d+ not spawned",a),re.findall(r"in place: done in \d+ ms",a),errs(mk)[:3])

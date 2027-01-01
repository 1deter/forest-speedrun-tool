SN="e2e-t2280-calm"; PH="static:ForestOverlay.Game.PlacesHeld"
def off(b_,a): return round(e2e.dist(nums(b_),a),2) if not b_.error else "gone"
def order(sid):
    """where in the plugin's list of just placed bodies the ones near him are"""
    q=g.run("release all","restore %s-src"%sid,"wait 0.1",*["get %s _it._all[%d].At"%(PH,i) for i in range(24)],errors_ok=True,timeout=300)[3:]
    o=[i for i,b_ in enumerate(q) if not b_.error and len(nums(b_))==3 and e2e.dist(nums(b_),(545,55,-13))<60]; show("list order, near him",o); g.run("wait 3"); return o
def held(sid,tag,ix,full=False,pre=3,post=22,shot=False):
    """a load with no wait; each NEW body (the plugin's own list of those it just placed) followed: `Body` = the handle read, its place against the state's file"""
    mk=r.mark(); full_=e2e.PREFIX+"held-"+tag; src=e2e.BRIDGE/(full_+".png"); e2e.remove([src]); T_=["get %s time"%UT,"get %s PlacedTime"%SP]; fl=[p_ for p_,t_,s_ in filed(sid)]
    one=T_+["get %s _it._all[%d].Body.position"%(PH,i) for i in ix]; L0=["get %s _it._all[%d].Body"%(PH,i) for i in ix]; k=len(one)
    q=g.run("release all","restore %s-src%s"%(sid," load" if full else ""),*(one*pre),*L0,*(one*3),"wait 0.05","shot "+full_ if shot else "wait 0.01",*((one+["wait 0.03"])*post),errors_ok=True,timeout=300)[2:]
    hs=[re.search(r"#-?\d+",str(b_.lines)) for b_ in q[pre*k:pre*k+len(ix)]]; H=[h.group(0) for h in hs if h]; rows=[q[j*k:(j+1)*k] for j in range(pre)]; c=pre*k+len(ix); rows+=[q[c+j*k:c+(j+1)*k] for j in range(3)]; c+=3*k+2; rows+=[q[c+j*(k+1):c+j*(k+1)+k] for j in range(post)]
    show(tag,"new bodies by handle",H); home=[None]*len(ix); mine=[None]*len(ix)
    for i in range(len(ix)):
        for w in rows[pre:]:
            if not w[2+i].error and len(nums(w[2+i]))==3: mine[i]=min(fl,key=lambda p_:e2e.dist(nums(w[2+i]),p_)); break
    show("   off the state's places, m: "+"; ".join("%.2f s %s"%(S.number(w[0])-S.number(w[1]),[off(w[2+i],mine[i]) if mine[i] else "?" for i in range(len(ix))]) for w in rows if S.number(w[0])-S.number(w[1])<30),"places",len(set(map(tuple,[m_ for m_ in mine if m_]))))
    w=g.run(*T_,*["get %s Transform.position"%h for h in H],*["get %s GameObject.name"%h for h in H],"type mutantScriptSetup 70 max=20",errors_ok=True); show("   by handle %.2f s"%(S.number(w[0])-S.number(w[1])),[off(w[2+i],mine[i]) for i in range(len(H))],[" ".join(b_.lines)[-32:] for b_ in w[2+len(H):2+2*len(H)]],[l.strip()[:90] for l in w[-1].lines])
    o=[]
    if shot: import shutil; time.sleep(0.5); shutil.move(str(src),str(r.folder/("held-"+tag+".png"))); show(r.folder/("held-"+tag+".png"))
    for z in range(5):
        w=g.run("wait 0.8",*T_,*["get %s Transform.position"%h for h in H],errors_ok=True)[1:]; o.append("%.1f s %s"%(S.number(w[0])-S.number(w[1]),[off(w[2+i],mine[i]) for i in range(len(H))]))
    show("   on: "+"; ".join(o)); pic("held-"+tag+"-late"); a=r.said(mk); show("   log",[l[-175:] for l in a.splitlines() if "moved off their" in l and "Bridge #" not in l],re.findall(r"in place: done in \d+ ms",a),re.findall(r"\d+ turned as captured|\d+ not spawned",a),errs(mk)[:4]); return H

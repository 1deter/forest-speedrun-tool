# every new body of a Quick load, all 19: is one under the ground later? At.y against its y at about 1.3, 3, 5 and 7 s
def fall(tag,full=False,n=19):
    mk=r.mark(); q=g.run("release all","restore %s-src%s"%(SN," load" if full else ""),"wait 0.1",*["get %s _it._all[%d].%s"%(PH,i,k) for i in range(n) for k in ("Body","At")],errors_ok=True,timeout=300)[3:]
    X=[(re.search(r"#-?\d+",str(q[2*i].lines)).group(0),nums(q[2*i+1])) for i in range(n) if not q[2*i].error]; o=[]
    for w_ in (0.6,1.2,1.5,1.5):
        w=g.run("wait %g"%w_,"get %s time"%UT,"get %s PlacedTime"%SP,*["get %s Transform.position"%h for h,a in X],errors_ok=True)[1:]
        o.append((round(S.number(w[0])-S.number(w[1]),1),[nums(b_) if not b_.error else None for b_ in w[2:]]))
    bad=[(X[i][0],i,[round(c,1) for c in X[i][1]],[(t,[round(c,1) for c in p[i]]) for t,p in o if p[i]]) for i in range(len(X)) if any(p[i] and p[i][1]<X[i][1][1]-6 for t,p in o)]
    show(tag,"bodies",len(X),"times",[t for t,p in o],"6 m and more under their place:",bad or "none",[l[-25:] for l in r.said(mk).splitlines() if "moved off their" in l and "Bridge #" not in l],errs(mk)[:2])
for z in range(5): fall("quick-%d"%z)

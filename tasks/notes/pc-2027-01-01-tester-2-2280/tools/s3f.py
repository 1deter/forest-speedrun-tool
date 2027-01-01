# step 3: no god mode, every new body tracked from 1 s on; he walks up to them; a jump = over 3 m between two reads, or back on the place after having left it
def fight(tag,ix,full=False,secs=13,walk=1.2):
    mk=r.mark(); HP="get static:TheForest.Utils.LocalPlayer Stats.Health"
    q=g.run("release all","restore %s-src%s"%(SN," load" if full else ""),"wait 0.1",*["get %s _it._all[%d].%s"%(PH,i,k) for i in ix for k in ("Body","At")],"set static:Cheats GodMode false",errors_ok=True,timeout=300)[3:]
    H=[re.search(r"#-?\d+",str(q[2*i].lines)).group(0) for i in range(len(ix))]; A=[nums(q[2*i+1]) for i in range(len(ix))]; one=["get %s time"%UT,HP]+["get %s Transform.position"%h for h in H]; rows=[]; k=len(one)
    try:
        g.run("wait 1",*(["axis Vertical 1 %g"%walk] if walk else [])); end=time.time()+secs
        while time.time()<end: w=g.run(*((one+["wait 0.06"])*8),errors_ok=True); rows+=[w[j*(k+1):j*(k+1)+k] for j in range(8)]; 
        pic(tag+"-end")
    finally: g.run("set static:Cheats GodMode true",errors_ok=True)
    T0=S.number(g.run("get %s PlacedTime"%SP)[0]); ts=[S.number(w[0])-T0 for w in rows]; hp=[S.number(w[1]) for w in rows]; show(tag,"reads %d, %.1f to %.1f s after, largest gap %.2f s"%(len(rows),ts[0],ts[-1],max(b_-a for a,b_ in zip(ts,ts[1:]))))
    for i in range(len(ix)):
        p=[nums(w[2+i]) for w in rows]; d=[e2e.dist(x,A[i]) for x in p]; sp=max((e2e.dist(a,b_)/max(t2-t1,.02),round(t2,1),round(e2e.dist(a,b_),1)) for a,b_,t1,t2 in zip(p,p[1:],ts,ts[1:]))
        show("  ",H[i],"from its place, each ~1.5 s:",[round(x,1) for x in d[::max(1,len(d)//9)]],"fastest %.0f m/s at %s s (%s m)"%sp)
    [show("   FAR",H[i],[(round(t,1),[round(c) for c in nums(w[2+i])]) for t,w in list(zip(ts,rows))[::6] if e2e.dist(nums(w[2+i]),A[i])>12][:14]) for i in range(len(ix)) if max(e2e.dist(nums(w[2+i]),A[i]) for w in rows)>45]
    show("   health",[(round(t,1),round(h)) for j,(t,h) in enumerate(zip(ts,hp)) if j==0 or abs(h-hp[j-1])>=1]); a=r.said(mk); show("   log",[l[-60:] for l in a.splitlines() if "moved off their" in l and "Bridge #" not in l],errs(mk)[:4])
fight("fight-full",[13,14,15],full=True,secs=20,walk=2.4)

# step 5: two throws by hand in one run, every Fire(Clone) the game has against the file's `lit`
t0=time.time(); sid="e2e-t2283-g3"; y=x.calm(r); seen={}
def throw(n):
    def go(r,out):
        g.run("press Fire1"); s_=seen.setdefault(n,{})
        for k in range(7):
            q=g.run(S.elapsed(r),"find Fire(Clone)","wait 0.4",errors_ok=True)
            for l in q[1].lines:
                m_=re.search(r"(#-?\d+)\s+\S*Fire\(Clone\)\d*\s+(\(.*?\))",l)
                if m_: s_.setdefault(m_.group(2),round(S.number(q[0]),1))
    return go
mk=r.mark(); A=[((F.X+2,F.Z-2),300,14),((640.3,-681.4),270,12)]
acts=[]
for i,(p,yaw,pitch) in enumerate(A): acts+=[(0.6 if not i else 0,lit(p,yaw,pitch),None),(0,throw("t%d"%i),None),(0,(),"g3p%d"%i),(0,("wait 8",),None)]
out=S.film(r,sid,acts,state={"hands":True})
show("lit",out.get("lit")); show(*["\n  %s %s"%v for v in seen.items()]); show("errs",errs(mk)[:5],[l[22:] for l in r.said(mk).splitlines() if "ires:" in l]); show(round(time.time()-t0))

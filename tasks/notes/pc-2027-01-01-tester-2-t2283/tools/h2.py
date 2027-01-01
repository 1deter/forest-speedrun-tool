# step 5, the last two: a bottle at two plants within 1 to 2 m of each other, twice
t0=time.time(); sid="e2e-t2283-h2"; flat=x.calm(r); seen={}
def go_lit(px,py,pz,yaw,pitch):
    def go(r,out):
        global y
        y=py; g.run("tp %.2f %.2f %.2f %d"%(px,py,pz,yaw),"wait 2"); lit((px,pz),yaw,pitch)(r,out)
    return go
def throw(n):
    def go(r,out):
        g.run("press Fire1"); s_=seen.setdefault(n,{})
        for k in range(9):
            q=g.run(S.elapsed(r),"find Fire(Clone)","wait 0.4",errors_ok=True)
            for l in q[1].lines:
                m_=re.search(r"(#-?\d+)\s+\S*Fire\(Clone\)\d*\s+(\(.*?\))",l)
                if m_: s_.setdefault(m_.group(2),round(S.number(q[0]),1))
    return go
mk=r.mark()
out=S.film(r,sid,[(0.6,go_lit(383.3,77,286,0,14),"h-a"),(0,throw("a"),"h-b"),(0,("wait 6",),None),(0,go_lit(402.5,75.5,275,0,14),"h-c"),(0,throw("b"),"h-d"),(0,("wait 6",),None)],state={"hands":True})
show("lit",out.get("lit")); show(*["\n  %s %s"%v for v in seen.items()]); show("errs",errs(mk)[:5],[l[22:] for l in r.said(mk).splitlines() if "ires:" in l]); show(round(time.time()-t0))

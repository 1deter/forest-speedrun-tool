# the run of L1 to L3: one molotov on bare ground; its flame's count in the game itself, pictures near 6.1 and 8.5 s after its light
t0=time.time(); sid="e2e-t2283-m"; y=x.calm(r); seen=[]; first=[None]
def reads(to,press=False):
    def go(r,out):
        if press: g.run("press Fire1")
        for k in range(60):
            q=g.run(S.elapsed(r),"find Fire(Clone)",errors_ok=True); t=S.number(q[0]); f=fires()
            if f and first[0] is None: first[0]=t
            seen.append((round(t,2),[ps(h)[:2] for h in f[:3]]))
            if first[0] and t-first[0]>=to: break
            g.run("wait 0.1")
    return go
mk=r.mark()
out=S.film(r,sid,[(0.6,lit((F.X+2,F.Z-2),300,30),None),(0,reads(5.6,True),"p6"),(0,reads(8.2),"p8"),(0,("wait 3",),None)],state={"hands":True})
show("lit",out.get("lit"),"moments",{k:round(v["t"],3) for k,v in out["at"].items()}); show(*["\n  %s"%(v,) for v in seen])
show("file",[l for l in raw(sid) if "|flame|" in l]); show("errs",errs(mk)[:5]); show(round(time.time()-t0))

t0=time.time(); sid="e2e-t2285-b"; S.view if 0 else None; x.leave(r); y=x.calm(r); got=[]
def go(r,out):
    g.run("press Fire1","wait 0.9"); hh=hs(); got.append(hh); got.extend(poll(S.elapsed(r),16,0.3,hh))
def t2(r,out): g.run("press Fire1","wait 1.6")
mk=r.mark()
out=S.film(r,sid,[(0.6,lit((F.X+2,F.Z-2),300,30),None),(0,go,None),(0,("wait 5",),None),(0,lit((F.X+6,F.Z+2),300,30),None),(0,t2,"n1"),(0,("wait 5",),None)],state={"hands":True})
show("lit",out.get("lit"),{k:round(v["t"],2) for k,v in out["at"].items()}); show(*["\n  %s"%(v,) for v in got]); show(errs(mk)[:4],round(time.time()-t0))

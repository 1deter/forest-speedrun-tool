# step 4: a burning bush; then the paused jumps at the run's own moments
t0=time.time(); sid="e2e-t2283-d"; y=x.calm(r); seen=[]
def what(r,out): seen.append((S.number(g.run(S.elapsed(r))[0]),[(h,ps(h)[:2]) for h in fires()[:6]]))
mk=r.mark()
out=S.film(r,sid,[(0.6,lit((650.3,-681.4),270,12),None),(0,("press Fire1","wait 1.3"),"d0"),(0,(),"d1"),(0,what,None),(0,(),"d2"),(0,what,None),(0,("wait 1",),"d3"),(0,("wait 6",),"d4")],state={"hands":True})
show("moments",{k:round(v["t"],2) for k,v in out["at"].items()},"lit",out.get("lit")); show(*["\n  %s"%(v,) for v in seen]); show("errs",errs(mk)[:5],[l[22:] for l in r.said(mk).splitlines() if "ires:" in l]); show(round(time.time()-t0))

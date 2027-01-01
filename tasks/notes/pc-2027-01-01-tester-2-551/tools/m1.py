t0=time.time(); sid="e2e-t2285-a"; g.run("release all","restore ql26 load","wait 2",errors_ok=True,timeout=300); y=x.calm(r); seen=[]
def sm(r,out): a=S.number(g.run(S.elapsed(r))[0]); v=small(); seen.append((a,v,S.number(g.run(S.elapsed(r))[0])))
mk=r.mark(); acts=[]
for i,yaw in enumerate((300,300)):
    acts+=[(0.6 if not i else 0,lit((F.X+2+4*i,F.Z-2+4*i),yaw,30),"m%dlit"%i),(0,("press Fire1","wait 1.0"),"m%da"%i),(0,sm,None),(0,("wait 0.3",),"m%db"%i),(0,sm,None),(0,("wait 0.8",),"m%dc"%i),(0,sm,None),(0,("wait 7",),"m%dd"%i)]
out=S.film(r,sid,acts,state={"hands":True})
show("moments",{k:round(v["t"],2) for k,v in out["at"].items()},"lit",out.get("lit")); show(*["\n  %s"%(v,) for v in seen]); show("errs",errs(mk)[:5]); show(round(time.time()-t0),r.folder)

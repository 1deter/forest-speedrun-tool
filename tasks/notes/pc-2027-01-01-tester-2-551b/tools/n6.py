t0=time.time(); sid="e2e-t2285-bomb"; x.leave(r); y=x.calm(r); got=[]
def throw(r,out):
    g.run("tp %.2f %.2f %.2f 300"%(F.X+2,y+0.2,F.Z-2),*S.tilt(5)); g.run(S.add(29,2),S.equip(29),"wait 2"); out["base"]=allps(); show("in hand",S.value(g.run("get %s Inventory.RightHand._itemId"%LP,errors_ok=True)[0]))
    g.run("press Fire1","wait 1"); 
    for k in range(16): got.append((round(S.number(g.run(S.elapsed(r))[0]),2),allps(),[n[:30] for n in re.findall(r"#-?\d+\s+(\S*(?:omb|xplo)\S*)","\n".join(g.run("type Rigidbody 40 max=30",errors_ok=True)[0].lines))][:3])); g.run("wait 0.35")
mk=r.mark(); out=S.film(r,sid,[(0.6,throw,None),(0,("wait 1",),"end")],state={"hands":True})
show("base",out.get("base"),{k:round(v["t"],2) for k,v in out["at"].items()}); show(*["\n  %s"%(v,) for v in got]); show(errs(mk)[:4],[l[22:200] for l in r.said(mk).splitlines() if re.search("bomb|explosion|blast",l,re.I) and "Bridge #" not in l][:6],round(time.time()-t0))

SID="e2e-r35-skin2"
ln = r.shared("line")
def deer(m=60): return s.nearest(r,"animalHealth",m,"deerGo")
def go(r,out):
    g.run("call static:Cheats set_NoEnemies true", errors_ok=True)
    g.run("tp 672 98 -693 90","wait 2")
    for _ in range(4):
        g.run('call %s "spawnanimal deer" true' % ln.path(r,"Execute"), "wait 1.5", errors_ok=True)
        if deer(): break
    found=deer(); out["deer"]=[list(map(str,f)) for f in found]
    if not found: return
    h=found[0][0]
    g.run(*face(h,4)); s.moment(r,out,"alive")
    g.run("call %s animalHealth.Hit 500"%h,"wait 2",errors_ok=True)
    body=s.nearest(r,"SkinAnimal",30); out["body"]=[list(map(str,b_)) for b_ in body]
    if not body: return
    k=body[0][0]
    g.run(*face(k,1.7,45)); g.run("wait 0.7"); s.moment(r,out,"dead")
    mat="get %s SkinAnimal.MyBody.material.name"%k
    t0=time.time(); g.run("hold Take 5")
    seen=[]
    for i in range(30):
        q=g.run(s.elapsed(r),mat,"get %s SkinAnimal.startedSkinning"%k,s.elapsed(r),errors_ok=True)
        seen.append([s.number(q[0]), (q[1].error or q[1].lines[0].split("=")[-1])[:60], (q[2].error or q[2].lines[0].split("=")[-1])[:30], s.number(q[3])])
        if q[1].error: break
    out["mat"]=seen
    g.run("release all","wait 0.5"); s.moment(r,out,"skinned")
out = s.film(r, SID, [(1.5,go,None),(0,("wait 0.5",),"end")], state={"hands":True})
show(json.dumps({k:out.get(k) for k in ("deer","body","mat")}) if 0 else str({k:out.get(k) for k in ("deer","body","mat")})); show({k:round(v["t"],2) for k,v in out["at"].items()})
show(*[l for l in out["said"] if "actors" in l or "bod" in l])
mark=s.show(r,SID)
s.beside(r,out,[n for n in ("alive","dead","skinned") if n in out["at"]],"the deer: alive, dead, skinned",crop=None)
show(*[l for l in r.said(mark).splitlines() if "Replay bod" in l])
s.over(r,mark)

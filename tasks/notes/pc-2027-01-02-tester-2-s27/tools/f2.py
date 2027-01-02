# the second film: the flock (fresh load, held on the lake), live meshes, a fish killed from above, a bird on the stones
g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true")
g.run("set %s %s._profilerExtraCfg.Value %s"%(e2e.PLUGIN,DV,WHAT),*(["call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV)] if g.get(e2e.PLUGIN,DV+"._profiler.Active")!="True" else []),"wait 4",errors_ok=True)
NM=rows(); MINE=[i for i,n in enumerate(NM) if re.search(r"SampleActors|\.Read\"|Membership|TryTake",n)]; F2={}
SH=(642.0,61.0,402.7)
def flock2(r_,out):
    g.run("tp %.1f %.1f %.1f 90"%SH,*S.tilt(5),"wait 2"); near=S.nearest(r,"newGooseAi",100); p_=me(); F2["near"]=sorted(round(math.dist(a,p_)) for _,a in near); S.moment(r,out,"flock"); F2["flock"]=wins(5); F2["near2"]=sorted(round(math.dist(a,me())) for _,a in S.nearest(r,"newGooseAi",100)); S.moment(r,out,"flock2")
    g.run("call %s %s.ToggleProfiler"%(e2e.PLUGIN,DV),errors_ok=True)
def fish2(r_,out):
    P0=(m39.POND[0],m39.POND[1]+1.5,m39.POND[2]); g.run("tp %.1f %.1f %.1f 0"%P0,"wait 1"); r.until("fish", lambda: len(S.nearest(r,"Fish",40))>3, 25)
    F2["live"]=[(h,val(h,"GameObject.name"),val(h,"Fish.mySkin.sharedMesh.name"),[round(v,1) for v in a]) for h,a in S.nearest(r,"Fish",40)][:9]; S.moment(r,out,"live")
    h=S.nearest(r,"Fish",40)[0][0]; ab=lambda: look((Q[0]-1.5,60.6,Q[2]),Q,62,0.06)
    Q=pl(h); ab(); S.moment(r,out,"a0"); F2["kill"]=[h,pl(h),S.number(g.run(S.elapsed(r))[0])]; g.run("call %s Fish.Hit 100"%h,"wait 0.7",errors_ok=True); Q=pl(h); ab(); S.moment(r,out,"a1"); F2["kill"].append(pl(h)); g.run("wait 3.6"); Q=pl(h); ab(); S.moment(r,out,"a5"); F2["kill"].append(pl(h))
def bird2(r_,out):
    g.run("tp %.1f %.1f %.1f 90"%SH,*S.tilt(25),"wait 2"); p_=me(); b_=S.nearest(r,"lb_Bird",600)
    if not b_: F2["bird"]="none"; return
    h=b_[0][0]; AT=(p_[0]+3,p_[1]-.95,p_[2]); g.run("set %s lb_Bird.enabled false"%h,"set %s Rigidbody.isKinematic true"%h,"set %s Transform.position %.2f,%.2f,%.2f"%((h,)+AT),"wait 1",errors_ok=True)
    F2["bird"]=[val(h,"GameObject.name"),val(h,"Transform.position"),S.number(g.run(S.elapsed(r))[0])]; S.moment(r,out,"b0"); q=g.run("set %s lb_Bird.enabled true"%h,"call %s lb_Bird.Hit 5"%h,"wait 0.4",errors_ok=True); F2["bird"]+=[a.error for a in q]; S.moment(r,out,"b1"); F2["bird"].append(val(h,"GameObject.activeInHierarchy")); g.run("wait 2.3"); S.moment(r,out,"b3")
OO=S.film(r,"e2e-s27-water",[(1.5,flock2,None),(0,fish2,None),(0,bird2,None),(0,("wait 0.5",),"end")],state={"hands":True})
F2["at"]={k:v["t"] for k,v in OO["at"].items()}; json.dump(F2,open("C:/ForestCopies/s27-f2.json","w"),default=str)
show({k:v for k,v in F2.items() if k!="flock"}); show([l[22:150] for l in OO["said"] if "actors" in l or "Warn" in l])
for f_,t in F2["flock"]: show("followed",f_,sorted([(k.strip('"'),)+tuple(v) for k,v in t.items() if v[2]>=0.05 or "ActorReader.Read" in k or "TryTake" in k],key=lambda v:-v[3]))

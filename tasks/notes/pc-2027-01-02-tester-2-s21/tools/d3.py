# the bird on the roof and the red one over the grass are not in the replay: every bird and its metres at the moment, beside the copies and where they stand
def allb(m=70):
    at=me(); return [(round(v[0],1),v[2].replace("(Clone)",""),tuple(round(c,1) for c in v[1])) for v in find0("lb_",(at[0],at[1]+1.6,at[2]),m) if "Target" not in v[2]]
def act_r(r,out):
    f_=x.first(r); out["birds"]={}
    for i in range(4):
        g.run("tp %.2f %.2f %.2f 275"%(f_.X,f_.Y+.05,f_.Z),*S.tilt(-8),"wait 0.4"); out["birds"]["roof-%d"%(i+1)]=allb(); S.moment(r,out,"roof-%d"%(i+1)); g.run("wait 1.5")
oz=S.film(r,"t1258-roof",[(1.5,act_r,None),(0,("wait 0.5",),"end")],state={"hands":True}); show([l[-110:] for l in oz["said"] if "actor" in l.lower()])
for k,v in oz["birds"].items(): show(k,round(oz["at"][k]["t"],2),v)
mk=S.show(r,"t1258-roof"); S.view(r,"FirstPerson"); CA=[float(v) for v in re.findall(r"-?\d+\.?\d*",S.value(g.run(S.camera(r))[0]))[:3]]
for n in list(oz["birds"]):
    g.run(*S.stand(r,oz["at"][n]["t"])); r.shot("rep-"+n); c=[]
    for l in g.run("type SkinnedMeshRenderer 5000 max=900",errors_ok=True,timeout=60)[0].lines:
        a=S.PLACE.search(l)
        if "ForestOverlay_Actor" in l and a: p_=tuple(float(v) for v in a.groups()); c.append((round(math.dist(p_,CA),1),re.search(r"Actor_\w+:(\w+)",l).group(1),p_))
    show("replay",n,sorted(set(c)))
x.leave(r); pairs=[]
for n in oz["birds"]:
    for k in ("run-","rep-"): Image.open(r.folder/(k+n+".png")).convert("RGB").crop((760,300,1160,600)).resize((600,450)).save(r.folder/("z"+k+n+".png"))
    pairs+=["zrun-"+n,"zrep-"+n]
sheet("roof-z",pairs,2,".png")

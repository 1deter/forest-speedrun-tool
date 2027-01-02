# T-1226 step 7, the run: 830 m off for 24 s, enemies on, four ways looked; what lives near him, which sounds start
R31=r.shared("31_far_things"); PL=R31.PLAIN; PR="call static:ForestOverlay.Game.SoundProbe %s"; ANI=("animalHealth","EnemyHealth","lb_Bird","Fish")
def near(at,m=70):
    """own living things of the game within m of a place: kind, metres, name, active or not"""
    o=[]
    for k,q in zip(ANI,g.run(*["type %s 5000 max=900"%k for k in ANI],errors_ok=True,timeout=60)):
        if q.error: o.append((k,q.error[:40])); continue
        for l in q.lines:
            a=S.PLACE.search(l)
            if a:
                d=sum((float(v)-w_)**2 for v,w_ in zip(a.groups(),at))**.5
                if d<m: o.append((k,round(d),l.split()[1].split("/")[-1][:28]))
    return sorted(o,key=lambda v:str(v[1]).zfill(5))
def sounds(tag):
    q=g.run(PR%"Report",errors_ok=True)[0]; l=[v.strip() for v in q.lines]; c={}
    for v in l:
        h=re.match(r'(\d+) x (event:\S+)(.*)',v.strip('"'))
        if h: c[h.group(2)]=(int(h.group(1)),h.group(3)[-34:])
    show(tag,l[0][:110],"kinds",len(c),c); return c
def looks(r,out):
    g.run(R31.at(PL,0),"wait 5","set static:Cheats NoEnemies false",PR%"Begin"); out["near"]=[]
    for y in (0,90,180,270):
        g.run(R31.at(PL,y),"wait 2.5"); S.moment(r,out,"y%d"%y); out["near"].append((y,near(PL)))
    out["snd"]=sounds("RUN"); g.run(PR%"End")
o7=S.film(r,"t1226-life",[(1.5,looks,None),(0,("wait 0.5",),"end")],state={"hands":True})
show({k:round(v["t"],2) for k,v in o7["at"].items()}); show("near in the run",o7["near"]); show([l[:160] for l in o7["said"] if "actor" in l.lower() or "sound" in l.lower()])
R=raw("t1226-life"); show("sound lines",[l[:110] for l in R if re.match(r"yn?\|",l)][:60]); show("marks",{k:round(v["t"],2) for k,v in o7["at"].items()})

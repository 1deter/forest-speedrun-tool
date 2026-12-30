SID="e2e-r35-boss3"
def girl():
    for l in lines("type EnemyHealth 200 max=60"):
        if re.search("girl",l,re.I) and "[inactive]" not in l: return re.match(r"\s*(#-?\d+)",l).group(1)
def planks(m): return [l.strip()[:120] for l in lines("type BreakWoodSimple %g max=30"%m) if "#" in l]
def enter(r,out):
    f35.awake(r)
    g.run("tp 53.9 -386.8 1319 180","wait 4")
    q=[l for l in lines("type SceneLoadTrigger all max=10") if "LoadEndgame" in l]; out["trigger"]=q[:1]
    h=re.match(r"\s*(#-?\d+)",q[0]).group(1)
    g.run("call %s Transform.parent.gameObject.SetActive true"%h,"call %s GameObject.SetActive true"%h,"wait 0.5")
    g.run("call %s SceneLoadTrigger.SetCanLoad true"%h,"call %s SceneLoadTrigger.ForceLoad"%h,"wait 8",errors_ok=True,timeout=120)
    out["setup"]=[l.strip()[:90] for l in lines("type setupGirlMutant all max=3")]
    if len(out["setup"])<2: r.stop("the endgame did not load: %s %s"%(q[:1],out["setup"]))
    g.run("tp -398 -348 432 180","wait 9"); out["girl0"]=girl(); s.moment(r,out,"boss-seat")
    out["planks"]=planks(120)
    
    if not out["girl0"] and "null" in str(g.get("static:TheForest.Utils.Scene","SceneTracker.EndgameBoss")): r.stop("she did not appear")
    g.run("tp -398 -350 404 180","wait 20"); s.moment(r,out,"boss-cut20"); g.run("wait 48",timeout=120)
def fightshot(n):
    def act(r,out):
        h=girl()
        if not h: out.setdefault("lost",[]).append(n); return
        g.run(*face(h,7,4)); 
        s.moment(r,out,n)
        one=[s.elapsed(r),"get %s Transform.position"%h,"get %s Transform.eulerAngles"%h,s.elapsed(r),"wait 0.03"]
        q=g.run(*(one*14),errors_ok=True); way=[]
        for i in range(14):
            a,z=s.number(q[5*i]),s.number(q[5*i+3]); p=s.PLACE.search("\n".join(q[5*i+1].lines)); e=s.PLACE.search("\n".join(q[5*i+2].lines))
            if None not in (a,z) and p: way.append([(a+z)/2,[float(v) for v in p.groups()],float(e.group(2)) if e else None])
        out.setdefault("ways",{})[n]=way
        g.run("wait 2.5")
    return act
NS=["boss-f%d"%i for i in range(1,8)]
def last(r,out): out["planks2"]=planks(120); out["here"]=x.here(r)
out=s.film(r,SID,[(1.5,enter,None)]+[(0,fightshot(n),None) for n in NS]+[(0,last,None),(0,("wait 0.5",),"end")],state={"hands":True})
show({k:out.get(k) for k in ("girl0","planks","planks2","lost","here")}); show({k:round(v["t"],2) for k,v in out["at"].items()})
show(*[l for l in out["said"] if "actors" in l or "bod" in l or "Warning" in l])
for n,w in out.get("ways",{}).items(): show(n,"moved",round(e2e.dist(w[0][1],w[-1][1]),2),"yaw",w[0][2],"->",w[-1][2])

if out.get("ways"):
    mark=s.show(r,SID)
    show(*[l[-260:] for l in r.said(mark).splitlines() if "Replay actors" in l])
    s.beside(r,out,[n for n in ["boss-seat","boss-cut20"]+NS if n in out["at"]],"the boss",crop=None)
    for n,w in out["ways"].items():
        off=[]
        for t_,at,yaw in w[::2]:
            g.run(*s.stand(r,t_)); near=[e2e.dist((p[0],0,p[2]),(at[0],0,at[2])) for _,p in f35.bodies(r,live=False)]
            off.append(round(min(near),2) if near else None)
        show(n,"copy off, m:",off)
    s.over(r,mark)

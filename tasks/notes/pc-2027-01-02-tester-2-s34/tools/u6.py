# the readings asked for: what a blueprint asks for and has, its outline roots
def gv(h,p): 
    q=g.run("get %s %s"%(h,p),errors_ok=True)[0]; return None if q.error else S.value(q)
def asks(h):
    o=[]
    for f in ("_requiredIngredients","_presentIngredients"):
        n=gv(h,"Craft_Structure.%s.Count"%f) or gv(h,"Craft_Structure.%s.Length"%f); k=int(n) if n and n.isdigit() else 0
        o.append((f[1:8],n,[(gv(h,"Craft_Structure.%s[%d]._itemID"%(f,i)),gv(h,"Craft_Structure.%s[%d]._amount"%(f,i))) for i in range(min(k,6))]))
    return o
def read(tag,near=12):
    roots=[v.split()[0] for v in (l.strip() for l in g.run("find WallChunkGhost",errors_ok=True)[0].lines) if re.match(r"#-?\d+\s+WallChunkGhost\b",v)]
    bp=[v.split()[0] for v in (l.strip() for l in g.run("find Ghost_Ex_WallDefensiveChunkReinforcement",errors_ok=True)[0].lines) if v.startswith("#")]
    gh=[(q[1][-60:],asks(q[0])) for q in ghosts(near)]; show(tag,"| blueprint",bp,"roots",roots,"|",gh); return gh
def setup(name,tries=1):
    b.clean(r); z=up("WallDefensive",660.0,-712.0,half=3); g.run(P_("Stand",660,-716.5,0),"wait 1",*S.tilt(5)); ln(P_("Make",WDR),"wait 1","press Build 3","wait 1.5")
    yy=nums(g.run("get %s Transform.position"%LP)[0])[1]; return (660.0,yy,-716.5)
def seek(yaws,tilts):
    for yw in yaws:
        for ti in tilts:
            p_=me(); g.run("tp %.2f %.2f %.2f %d"%(p_[0],p_[1]+.05,p_[2],yw),*S.tilt(ti)); q=ln("wait .25",GA+"._tmpAnchor",GA+"._anchor1")
            if "#" in q[1]: show("anchor at yaw",yw,"tilt",ti,q[1:]); return True
    return False
def plats_(r_,o): o["p"]=[up("Platform",X,-745.0,half=2) for X in (636.0,650.0)]; g.run(P_("Stand",648,-752,0),"wait 1.2",*S.tilt(-8))
def bridge_(r_,o):
    global GA
    for X,yw in ((641.3,90),(655.3,270)):
        g.run("tp %.1f 108.9 -738.2 %d"%(X,yw),"wait 1.2")
        if yw==90: ln(P_("Make","PlatformBridge"),"wait .7"); GA="get %s BridgeArchitect"%re.search(r"#-?\d+",ln(GH)[0]).group(0)
        seek((yw,),(50,45,55)); ln("press Fire1 3","wait .5")
    o["b"]=ln(GA+"._anchor2","press Build 3","wait 1",GH); g.run(P_("Stand",648,-752,0),"wait 1.2",*S.tilt(-8))
def bridge2_(r_,o): o["b2"]=ln(P_("Build",648,-738,8),"wait 1.5")
b.clean(r); o={}; plats_(r,o); bridge_(r,o); yy=nums(g.run("get %s Transform.position"%LP)[0]); show(o.get("p"),o.get("b")); read("6 bridge placed",40)
U6="e2e-s34-brdg%s"%time.strftime("%M%S"); x.clock(r).make_state(r,U6,tuple(yy),narrow=True,hands=True); g.run("restart "+U6,"wait 2.5",timeout=200); read("6 bridge after RESTART",40)
b.clean(r); show(errs(MK)[:5])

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
# one stick in by the game's own key, RESTART; then finished, RESTART
P0=setup("x"); U3="e2e-s34-one%s"%time.strftime("%M%S"); x.clock(r).make_state(r,U3,P0,narrow=True,hands=True); read("3 captured, untouched")
g.run(S.add(57,5),"wait 0.4",P_("Stand",660,-715.0,0),"wait 0.6",*S.tilt(25)); r.shot("u3-a")
for k in range(3):
    g.run("press Take 3","wait 0.8"); a=read("3 after Take %d"%(k+1))
    if a and a[0][1][1][2][0][1]!="0": break
r.shot("u3-b"); g.run("restart "+U3,"wait 2.5",timeout=200); read("3 RESTART after a stick"); 
g.run(P_("Stand",660,-716.5,0),"wait 0.5",*S.tilt(5)); ln(P_("Build",660,-712,4),"wait 1.5"); read("4 finished"); g.run("restart "+U3,"wait 2.5",timeout=200); read("4 RESTART after the finish")
grid("u3",["u3-a","u3-b"],cols=2)

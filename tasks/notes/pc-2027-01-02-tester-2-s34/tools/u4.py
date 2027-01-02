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
# one stick by the blueprint's own AddIngredient, RESTART; a plain wall and a platform bridge through one untouched RESTART
P0=setup("x"); U4="e2e-s34-stick%s"%time.strftime("%M%S"); x.clock(r).make_state(r,U4,P0,narrow=True,hands=True); h_=ghosts(12)[0][0]; g.run(S.add(57,5),"wait 0.3")
show(ln("call %s Craft_Structure.AddIngredient 0"%h_,"wait 1")); read("3 one stick in"); g.run("restart "+U4,"wait 2.5",timeout=200); read("3 RESTART after one stick")
b.clean(r); was=ghosts(30); g.run(P_("Stand",660,-716,0),"wait 0.5",P_("Make","WallDefensive"),"wait 0.5",P_("Aim",660,-712,3),"wait 0.2"); show(ln(P_("Place"),"wait 1.2")); U5="e2e-s34-wall%s"%time.strftime("%M%S"); read("6 wall placed",30)
x.clock(r).make_state(r,U5,P0,narrow=True,hands=True); g.run("restart "+U5,"wait 2.5",timeout=200); read("6 wall after RESTART",30)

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
# a Full load of a state with an untouched one, then a RESTART-like Quick load of the same state; before it a platform bridge through one RESTART
def brd():
    b.clean(r); z1=up("PlatformBridge",0,0) if 0 else None
P0=setup("x"); Q5="e2e-s34-full%s"%time.strftime("%M%S"); show(ln("capture "+Q5,"wait 1",t=120)); read("5 captured")
show(ln("restore "+Q5+" load","wait 6",t=400)); show("in game",e2e.in_game(g)); read("5 after the Full load"); r.shot("u5-full")
g.run("restore "+Q5,"wait 2.5",timeout=200,errors_ok=True); read("5 Quick load after the Full load"); g.run("restore "+Q5,"wait 2.5",timeout=200,errors_ok=True); read("5 Quick load again")
show([l[21:200] for l in r.said(MK).splitlines() if "done in" in l or "Full load" in l][-4:])

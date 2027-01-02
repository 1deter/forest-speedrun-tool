# an unfinished reinforcement through RESTART: outlines in the scene, what it asks for, before and after each
def count_():
    l=[v.strip() for v in g.run("find WallChunkGhost",errors_ok=True)[0].lines if "#-" in v]; f=[v for v in g.run("find Ghost_Ex_WallDefensiveChunkReinforcement",errors_ok=True)[0].lines if "#-" in v]
    gh=[q for q in ghosts(20)]; h=gh[0][0] if gh else None
    c=ln(*["get %s Craft_Structure._requiredIngredients[%d]._amount"%(h,i) for i in (0,1)]) if h else None
    rs=[v.strip().split()[0] for v in f]; lc=[ln("get %s WallDefensiveChunkReinforcement.%s"%(q,w_))[0][-60:] for q in rs[:2] for w_ in ("_logCount","_initialized","_wallRoot")]
    return {"outlines":[v[:70] for v in l],"blueprints":len(f),"need":c,"script":lc}
b.clean(r); MK4=r.mark(); up("WallDefensive",660.0,-712.0,half=3); g.run(P_("Stand",660,-716.5,0),"wait 1",*S.tilt(5)); ln(P_("Make",WDR),"wait 1","press Build 3","wait 1.5"); show("placed",count_()); r.shot("d-placed")
A4="e2e-s34-rst%s"%time.strftime("%M%S"); yy=nums(g.run("get %s Transform.position"%LP)[0])[1]
x.clock(r).make_state(r,A4,(660.0,yy,-716.5),narrow=True,hands=True); show("state made",count_())
for i in (1,2): g.run("restart "+A4,"wait 3",timeout=200); show("RESTART",i,count_()); r.shot("d-r%d"%i)
show([l[21:300] for l in r.said(MK4).splitlines() if re.search(r"Savestate|einforcement",l) and "Bridge" not in l][-8:],errs(MK4)[:4])
g.run(P_("Stand",660,-716.5,0),"wait 0.8",*S.tilt(5)); show(ln(P_("Build",660,-712,4),"wait 1.5")); show("finished",count_()); r.shot("d-fin"); grid("p4",["d-placed","d-r1","d-r2","d-fin"],box=(.2,.1,.8,.95))

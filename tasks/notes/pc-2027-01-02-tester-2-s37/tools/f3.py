# the floor placed, unfinished; a spot there, three RESTARTs, its look, finished
def fg(t):
    for l in [l.strip() for l in g.run("find Ghost_Ex_Floor",errors_ok=True)[0].lines if l.strip().startswith("#")][:2]:
        j=l.split()[0]; show(t,l[:80],[a.split("Architect.")[-1][:40] for a in ln(*["get %s FloorArchitect.%s"%(j,f) for f in ("_initialized","_wasPlaced","_wasBuilt","_multiPointsPositions.Count")])])
    hs=[l.split()[0] for l in g.run("type Craft_Structure 40 max=20",errors_ok=True)[0].lines if "Floor" in l]; show(t,[(h_,asks(h_)) for h_ in hs[:2]])
V=(P_("Stand",668,-716,315),"wait .8",*S.tilt(2)); dr=lambda n:[t for t in (b.listed(r,n,660,-709.5,12) or []) if "Floor" in t.root]
k0=r.mark(); ln(P_("Stand",657.2,-703,180),"wait .7",*S.tilt(-12),"wait .3"); ln("press Build 3","wait 1.5"); show("hands",ln(GH)[0][-40:]); fg("placed"); show(errs(k0)[:4]); assert "null" in ln(GH)[0]
g.run(*V); r.shot("f3-a"); la=dr("f3a"); N="e2e-s37-floor%s"%time.strftime("%M%S"); yy=nums(g.run("get %s Transform.position"%LP)[0]); x.clock(r).make_state(r,N,tuple(yy),narrow=True,hands=True)
for n_ in (1,2,3): rs(N); fg("RESTART %d"%n_)
g.run(*V); r.shot("f3-b"); lb=dr("f3b"); show("drawn",len(la),"->",len(lb),[(d_[0],d_[1].root[-30:],str(d_[2])[:60]) for d_ in b.ALL.differences(la,lb)][:5])
k0=r.mark(); show(ln(P_("Build",660,-709.5,8),"wait 1.5")[0]); g.run(*V); r.shot("f3-c"); lc=dr("f3c"); show("blueprint meshes left",len([t for t in lc if "Ghost" in t.root]),"of",len(lc),errs(k0)[:3]); ln("tp 660 101.5 -709.5 180","wait 1.5"); show("stands on it",me())
ln("restart "+N,"wait 2.5",t=200); fg("RESTART after the finish")
grid("f3",["f3-a","f3-b","f3-c"],cols=3,box=(0,0,1,1),w=620)

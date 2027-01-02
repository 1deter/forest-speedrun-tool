# T-2895 step 4: each kind placed by hand's own PlaceGhost, unfinished, one RESTART: needed, drawn, then finished
KN={"Floor":(636.0,-712.0,2,"Floor"),"Stairs":(600.0,-712.0,2,"Stairs"),"Roof":(654.0,-712.0,2,"Roof"),"WallEx":(660.0,-712.0,3,"Wall")}
def list_(n,X,Z): return [t for t in (b.listed(r,n,X,Z,10) or []) if "Ghost" in t.root or "Built" in t.root]
def kind_(k,zip_=False):
    b.clean(r); X,Z,hf,w=KN.get(k,(636.0,-712.0,3,"Zipline")); was={h[0] for h in ghosts(90)}
    g.run(P_("Stand",X,Z-4,0),"wait 0.5",P_("Make",k),"wait 0.6",errors_ok=True)
    if zip_:
        q=re.search(r"#-?\d+",ln(GH)[0]); show("zip ghost",ln(GH)[0][-90:])
        if not q: return None
        y0=me()[1]; A="set %s ZiplineArchitect."%q.group(0)
        g.run(*[v for n,px in (("_gate1",628.0),("_gate2",650.0)) for v in (A+n+".transform.parent null",A+n+".transform.position %.1f,%.1f,-712"%(px,y0-1.5+(3 if n=="_gate1" else 0)))],"wait 0.5",errors_ok=True)
    else: g.run(P_("Aim",X,Z,hf),"wait 0.2",errors_ok=True)
    a=ln("call %s Create.PlaceGhost false"%LP if zip_ else "press Build 3" if k in HAND else P_("Place"),"wait 1.2"); new=[h for h in ghosts(90) if h[0] not in was]; show(k,a[0][-80:],[(h[1][-44:],h[2],h[3],asks(h[0])) for h in new])
    if not new: show("no blueprint; finished ones near",ln("find Ex_%sBuilt"%w)[0][-90:]); return None
    gx,gz=new[0][2:4]; st=(P_("Stand",gx,gz-10,0),"wait 0.8",*S.tilt(3)); g.run(*st); r.shot("t4-%s-a"%k); la=list_("t4a-"+k,gx,gz)
    N="e2e-s36-%s%s"%(k.lower(),time.strftime("%M%S")); yy=nums(g.run("get %s Transform.position"%LP)[0]); x.clock(r).make_state(r,N,tuple(yy),narrow=True,hands=True); rs(N)
    n2=[h for h in ghosts(90) if h[0] not in was]; show(k,"after RESTART same object",[h[0] for h in new]==[h[0] for h in n2],[asks(h[0]) for h in n2]); g.run(*st); r.shot("t4-%s-b"%k); lb=list_("t4b-"+k,gx,gz)
    gk=lambda L:len([t for t in L if "Ghost" in t.root]); show(k,"drawn",gk(la),"->",gk(lb),"differences",[(d[0],d[1].root,str(d[2])[:40]) for d in b.ALL.differences(la,lb) if "Ghost" in d[1].root][:5])
    m0=r.mark(); show(k,"finish",ln(P_("Build",gx,gz,5),"wait 1.5")[0][-70:],"left",len([h for h in ghosts(90) if h[0] not in was]),errs(m0)[:4]); g.run(*st); r.shot("t4-%s-c"%k); lc=list_("t4c-"+k,gx,gz); show(k,"blueprint meshes left",gk(lc))
    PS.extend("t4-%s-%s"%(k,c) for c in "abc")
PS=[]; HAND=("Floor","Roof")
for k in ("Roof","WallEx","ZiplineLong" if 0 else "Floor"): kind_(k)
grid("t4y",PS,cols=3,box=(.05,.15,.85,.95)) if PS else 0

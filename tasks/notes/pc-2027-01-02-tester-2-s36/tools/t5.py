# T-2895 step 5: meshes (the drawn ones, by the Dev build's own list) of a floor and a wall BUILT by hand, before and after RESTART
import collections
def mesh(tag):
    o={}
    for n,X in (("floor",636.0),("wall",660.0)):
        c=collections.Counter((t.sort,t.root) for t in (b.listed(r,"t5-"+n,X,-712.0,9) or []) if b.MADE.search(t.root)); o[n]=dict(c)
    hs=[l.strip()[:70] for n in ("Ex_FloorBuilt","Ex_WallChunkBuilt") for l in g.run("find %s"%n,errors_ok=True)[0].lines if l.strip().startswith("#")][:4]
    show(tag,o,"objects in the scene",ln("find Ex_FloorBuilt","find Ex_WallChunkBuilt")[0][-30:],[(h.split()[0],h.split()[1],gv(h.split()[0],"Transform.childCount")) for h in hs])
b.clean(r); mesh("5 bare ground"); up("Floor",636.0,-712.0,half=4)
k_=[h for h in ghosts(60) if "Floor" in h[1]]; show(k_,ln(P_("Build",636,-712,8),"wait 1.5"))
up("WallEx",660.0,-712.0,half=3); g.run(P_("Stand",648,-722,0),"wait 1"); mesh("5 built")
U5="e2e-s36-built%s"%time.strftime("%M%S"); yy=nums(g.run("get %s Transform.position"%LP)[0]); x.clock(r).make_state(r,U5,tuple(yy),narrow=True,hands=True)
g.run(P_("Stand",648,-722,0),"wait 0.6",*S.tilt(5)); mesh("5 captured"); r.shot("t5-a")
for i in (1,2,3): rs(U5); mesh("5 RESTART %d"%i)
g.run(P_("Stand",648,-722,0),"wait 0.6",*S.tilt(5)); r.shot("t5-b"); grid("t5",["t5-a","t5-b"],cols=2,box=(0,0,1,1),w=640)

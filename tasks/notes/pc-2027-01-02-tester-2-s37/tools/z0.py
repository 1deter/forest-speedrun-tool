# zipline by hand: what the game says of the place, then one real click for the first end
b.clean(r); PL="get %s Create.BuildingPlacer."%LP
def zst(t):
    q=re.search(r"#-?\d+",ln(GH)[0]); i=q.group(0) if q else None
    if not i: show(t,"nothing in the hands"); return None
    Z="get %s ZiplineArchitect."%i; v=ln(Z+"_gate1.transform.parent",Z+"_gate2.transform.parent",PL+"Clear",PL+"ClearOfCollision",PL+"OnDynamicClear",Z+"_gate1.transform.position",Z+"_gate2.transform.position",Z+"_ziplineRoot"); show(t,[a.split("=",1)[-1].strip()[-46:] for a in v]); return i
k0=r.mark(); ln(P_("Stand",632,-664,270),"wait 1",*S.tilt(20)); show(ln(P_("Make","Zipline"),"wait 1")); zst("held"); r.shot("z0-a")
r.real("click",0.1,960,540); g.run("wait .6"); zst("after the real click")
if "null" not in ln("get %s ZiplineArchitect._gate1.transform.parent"%re.search(r"#-?\d+",ln(GH)[0]).group(0))[0]: ln("press Fire1 3","wait .6"); zst("after Fire1")
r.shot("z0-b"); grid("z0",["z0-a","z0-b"],cols=2,box=(0,0,1,1),w=640)
for X,Z in ((612,-656),(600,-650),(585,-644),(570,-638),(560,-634),(540,-620)):
    ln(P_("Stand",X,Z,270),"wait .8",*S.tilt(20)); show((X,Z),me()); zst("there")

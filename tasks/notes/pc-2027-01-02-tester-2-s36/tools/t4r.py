# step 4: the roof and the zipline (names with a space are read too), and what the floor asks for as it is placed
def ghosts(near=60):
    o=[]
    for l in g.run("type Craft_Structure %d max=20"%near,errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(.+?)\s+\([-\d.]+,",l); a=S.PLACE.search(l)
        if h and a: o.append((h.group(1),h.group(2),float(a.group(1)),float(a.group(3))))
    return o
kind_("Roof")
EN=str(ln("type Craft_Structure 1")[0])[:1]; KN["ZipLine"]=(640.0,-712.0,5,"Zipline")
for nm in ("Zipline","ZipLine"):
    if "holds" in ln(P_("Make",nm),"wait .3")[0]: KN[nm]=(640.0,-712.0,5,"Zipline"); kind_(nm); break
b.clean(r); X,Z,hf,w=KN["Floor"]; ln(P_("Stand",X,Z-4,0),"wait 0.5",P_("Make","Floor"),"wait 0.5",P_("Aim",X,Z,4),"wait 0.2"); h_=re.search(r"#-?\d+",ln(GH)[0]).group(0); A="get %s FloorArchitect._craftStructure"%h_
show("Floor",ln(P_("Place"),A+"._requiredIngredients.Count",A+"._requiredIngredients[0]._amount",A+"._presentIngredients[0]._amount",A+"._requiredIngredients[0]._itemID"))
grid("t4z",PS,cols=3,box=(.05,.15,.85,.95)) if PS else 0

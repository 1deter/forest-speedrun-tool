# the zipline as a player lays it: one end by Fire1, walk on, the other by Build; RESTART; finished
def ghosts(near=60):
    o=[]
    for l in g.run("type Craft_Structure %d max=20"%near,errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(.+?)\s+\([-\d.]+,",l); a=S.PLACE.search(l)
        if h and a: o.append((h.group(1),h.group(2),float(a.group(1)),float(a.group(3))))
    return o
def zl(t):
    hs=[l.strip() for l in g.run("find Ghost_Ex_Zipline",errors_ok=True)[0].lines if l.strip().startswith("#")]
    for h in hs[:2]:
        i=h.split()[0]; q=ln(*["get %s ZiplineArchitect.%s"%(i,f) for f in ("_initialized","_wasPlaced","_wasBuilt","enabled","_ziplineRoot","_gate1","_gate2")],"get %s GameObject.activeInHierarchy"%i); show(t,h[:80],[v.split("Architect.")[-1][:60] for v in q]); 
    show(t,[(x_[0],asks(x_[0])) for x_ in ghosts(60) if "Zip" in x_[1]])
b.clean(r); k0=r.mark(); ln(P_("Stand",630,-712,90),"wait 1",*S.tilt(25)); show(ln(P_("Make","Zipline"),"wait 1",GH)[-1]); zl("in the hands"); show(ln("press Fire1 3","wait .6")); zl("one end")
for X in (640,652): ln(P_("Stand",X,-712,90),"wait .8",*S.tilt(25)); zl("at %d"%X)
show(ln("press Build 3","wait 1.5")); zl("placed"); show(ln(GH),errs(k0)[:4]); r.shot("zg-b")
small("zg-b","zg",None,700)

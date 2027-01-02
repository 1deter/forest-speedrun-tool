# the zipline again, real mouse for the first end: one end by Fire1, walk on, the other by Build; RESTART; finished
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
b.clean(r); k0=r.mark(); ln(P_("Stand",630,-712,90),"wait 1",*S.tilt(12)); ln(P_("Make","Zipline"),"wait 1")
r.real("click",0.1,960,540); g.run("wait 1"); z_=ln("find Ghost_Ex_Zipline")[0]; i_=re.search(r"#-?\d+",z_).group(0); Zg="get %s ZiplineArchitect."%i_
show("after a real click",ln(Zg+"_gate1.transform.parent",Zg+"_ziplineRoot",Zg+"_gate1.transform.position"))
if "null" not in ln(Zg+"_gate1.transform.parent")[0]: show("press Take",ln("press Take 3","wait .6",Zg+"_gate1.transform.parent")[-1]); show("press Craft",ln("press Craft 3","wait .6",Zg+"_gate1.transform.parent")[-1])
ln(P_("Stand",652,-712,90),"wait 1",*S.tilt(12)); show("at the other end",ln("wait .6",Zg+"_ziplineRoot",Zg+"_gate2.transform.position")); show(ln("press Build 3","wait 1.5")); zl("placed"); r.shot("zg-c"); small("zg-c","zg",None,600); show(errs(k0)[:4])

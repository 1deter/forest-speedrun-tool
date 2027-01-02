# the second end by a real click, placed by the real E key; a spot there, RESTART; what it asks for and its look
def ghosts(near=90):
    o=[]
    for l in g.run("type Craft_Structure %d max=20"%near,errors_ok=True)[0].lines:
        h=re.match(r"\s*(#-?\d+)\s+(.+?)\s+\([-\d.]+,",l); a=S.PLACE.search(l)
        if h and a: o.append((h.group(1),h.group(2),float(a.group(1)),float(a.group(3))))
    return o
def zg(t):
    for l in [l.strip() for l in g.run("find Ghost_Ex_Zipline",errors_ok=True)[0].lines if l.strip().startswith("#")][:2]:
        i=l.split()[0]; show(t,i,l[-60:],[a.split("Architect.")[-1][:58] for a in ln(*["get %s ZiplineArchitect.%s"%(i,f) for f in ("_initialized","_wasPlaced","_wasBuilt","_ziplineRoot","_gate1.transform.position","_gate2.transform.position")],"get %s GameObject.activeInHierarchy"%i)])
    show(t,[(h[0],h[1][-40:],asks(h[0])) for h in ghosts(200) if "Zip" in h[1]])
k0=r.mark(); ln(P_("Stand",585,-644,270),"wait 1",*S.tilt(20)); r.real("click",0.1,960,540); g.run("wait .6"); zg("second end"); r.shot("z1-a")
r.real("key",0,0x12,0.06); g.run("wait 1.5"); show("in the hands",ln(GH)[0][-60:]); zg("placed"); show(errs(k0)[:4])
V=(P_("Stand",600,-668,300),"wait 1",*S.tilt(0)); g.run(*V); r.shot("z1-b"); la=[t for t in (b.listed(r,"z1a",600,-653,45) or []) if "Zip" in t.root]; show("drawn",len(la))
N="e2e-s37-zip%s"%time.strftime("%M%S"); yy=nums(g.run("get %s Transform.position"%LP)[0]); x.clock(r).make_state(r,N,tuple(yy),narrow=True,hands=True); open("C:/ForestCopies/s37-n.txt","w").write(N)
for n_ in (1,2,3): rs(N); zg("RESTART %d"%n_)
g.run(*V); r.shot("z1-c"); lb=[t for t in (b.listed(r,"z1b",600,-653,45) or []) if "Zip" in t.root]; show("drawn",len(la),"->",len(lb),[(d_[0],d_[1].root[-30:],str(d_[2])[:60]) for d_ in b.ALL.differences(la,lb)][:5])
grid("z1",["z1-a","z1-b","z1-c"],cols=3,box=(0,0,1,1),w=620)

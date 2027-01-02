# the zipline alone: what it is right after the placing, later, and after RESTART
exec("".join(open("tasks/notes/pc-2027-01-02-tester-2-s36/tools/t4r.py",encoding="utf-8").read().split('kind_("Roof")')[0])) if 0 else None
def zl(t):
    hs=[l.strip() for l in g.run("find Ghost_Ex_Zipline",errors_ok=True)[0].lines if l.strip().startswith("#")]
    for h in hs[:2]:
        i=h.split()[0]; q=ln(*["get %s ZiplineArchitect.%s"%(i,f) for f in ("_initialized","_wasPlaced","_wasBuilt","enabled","_ziplineRoot","_gate1","_gate2")],"get %s GameObject.activeInHierarchy"%i); show(t,h[:80],[v.split("Architect.")[-1][:60] for v in q]); 
    show(t,[(x_[0],asks(x_[0])) for x_ in ghosts(60) if "Zip" in x_[1]])
b.clean(r); X,Z=640.0,-712.0; k0=r.mark()
show(ln(P_("Stand",X,Z-4,0),"wait 0.5",P_("Make","Zipline"),"wait 0.6",P_("Aim",X,Z,5),"wait 0.3")); zl("in the hands"); show(ln(P_("Place"),"wait .1")); zl("0.1 s"); g.run("wait 1.5"); zl("1.6 s"); g.run(P_("Stand",640,-722,0),"wait 1.5",*S.tilt(3)); zl("3 s"); r.shot("zg-a"); show(errs(k0)[:5])

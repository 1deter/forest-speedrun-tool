# where the second end may stand: Fire1 tried round the first, until the game takes it
i=re.search(r"#-?\d+",ln(GH)[0]).group(0); Z="get %s ZiplineArchitect."%i; PL="get %s Create.BuildingPlacer."%LP; t0=time.time(); hit=None
for D in (0,10):
    for yw in range(0,360,30):
        X=621.7+D*math.sin(math.radians(yw)); Q=-663.1+D*math.cos(math.radians(yw))
        q=g.run(P_("Stand",X,Q,yw),"wait .45",*S.tilt(14),"wait .15","press Fire1 2","wait .2",Z+"_gate2.transform.parent",Z+"_gate2.transform.position",PL+"ClearOfCollision",errors_ok=True)
        v=[" ".join(a.lines).split("=",1)[-1].strip()[:40] for a in q[-3:]]
        if "null" in v[0]: hit=(X,Q,yw); break
        show(D,yw,v[1:])
    if hit: break
show("taken from",hit,"s",round(time.time()-t0)); r.shot("z2-a"); small("z2-a","z2",None,640)

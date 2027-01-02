# afresh: first end by a real click, then where is the second one free; no Fire1 over the bridge
b.clean(r); ln("call %s Create.CancelPlace"%LP,"wait .5"); show("hands",ln(GH)[0][-40:]); PL="get %s Create.BuildingPlacer."%LP
ln(P_("Stand",632,-664,270),"wait 1",*S.tilt(20)); show(ln(P_("Make","Zipline"),"wait 1")[0]); i=re.search(r"#-?\d+",ln(GH)[0]).group(0); Z="get %s ZiplineArchitect."%i
r.real("click",0.1,960,540); g.run("wait .5"); show("first",ln(Z+"_gate1.transform.parent",Z+"_gate1.transform.position")); t0=time.time()
for D in (0,6,12,20):
    for yw in range(0,360,45):
        X=621.7+D*math.sin(math.radians(yw)); Q=-663.1+D*math.cos(math.radians(yw))
        q=ln(P_("Stand",X,Q,yw),"wait .5",*S.tilt(14),"wait .2",Z+"_gate2.transform.position",PL+"Clear",PL+"ClearOfCollision",PL+"OnDynamicClear")[-4:]
        show(D,yw,[a.split("=",1)[-1].strip()[:28] for a in q])
show("s",round(time.time()-t0))

# a floor laid by hand on the two walls: corner by corner with a real click
b.clean(r); ln(P_("Stand",657.2,-716,0),"wait 1",*S.tilt(0)); show(ln(P_("Make","Floor"),"wait 1")[0]); i=re.search(r"#-?\d+",ln(GH)[0]).group(0); Z="get %s FloorArchitect."%i; PL="get %s Create.BuildingPlacer."%LP
def fl(t): show(t,[a.split("=",1)[-1].strip()[-44:] for a in ln(Z+"_autofillmode",Z+"CurrentSupport",Z+"SupportHeight",Z+"_multiPointsPositions.Count",PL+"Clear",PL+"OnDynamicClear",PL+"transform.position","get %s Transform.position"%i)])
fl("held")
for k,(X,Q,yw) in enumerate(((657.2,-716,0),(662.8,-716,0),(662.8,-703,180),(657.2,-703,180),(657.2,-716,0))):
    ln(P_("Stand",X,Q,yw),"wait .7",*S.tilt(-8),"wait .4"); fl("before %d"%k); r.real("click",0.1,960,540); g.run("wait .4"); fl("after %d"%k)
    if k in (0,4): r.shot("f1-%d"%k)
grid("f1",["f1-0","f1-4"],cols=2,box=(0,0,1,1),w=620)

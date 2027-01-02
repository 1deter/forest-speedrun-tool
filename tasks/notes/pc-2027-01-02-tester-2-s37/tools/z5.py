# the placer's own place had become NaN (a stand on the first end itself): put right; then the scan at >= 8 m off it
b.clean(r); ln("call %s Create.CancelPlace"%LP,"wait .5"); PL="get %s Create.BuildingPlacer."%LP
ln(P_("Stand",632,-664,270),"wait 1",*S.tilt(20)); show(me(),ln("set %s Create.BuildingPlacer.transform.localPosition 0,0,6"%LP,"wait .3",PL+"transform.position"))
show(ln(P_("Make","Zipline"),"wait 1")[0]); i=re.search(r"#-?\d+",ln(GH)[0]).group(0); Z="get %s ZiplineArchitect."%i
r.real("click",0.1,960,540); g.run("wait .5"); show("first",ln(Z+"_gate1.transform.parent",Z+"_gate1.transform.position")); t0=time.time(); ok=[]
A1=pl(re.search(r"#-?\d+",ln(Z+"_gate1")[0]).group(0)); show(A1)
if A1[0]==A1[0]:
  for D in (4,10,18,28):
    for yw in range(0,360,40):
        X=A1[0]+D*math.sin(math.radians(yw)); Q=A1[2]+D*math.cos(math.radians(yw))
        q=[a.split("=",1)[-1].strip()[:28] for a in ln(P_("Stand",X,Q,yw),"wait .5",*S.tilt(14),"wait .2",Z+"_gate2.transform.position",PL+"Clear")[-2:]]
        show(D,yw,q)
show("s",round(time.time()-t0))

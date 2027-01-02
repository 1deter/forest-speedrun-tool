# the second end by real clicks at the places lower down
i=re.search(r"#-?\d+",ln(GH)[0]).group(0); Z="get %s ZiplineArchitect."%i; A1=pl(re.search(r"#-?\d+",ln(Z+"_gate1")[0]).group(0))
show("rope ends",ln("call %s ZiplineArchitect.get_Gate1RopePosition"%i,"call %s ZiplineArchitect.get_Gate2RopePosition"%i))
for D,yw in ((28,0),(28,320),(18,0),(18,320),(28,280),(4,0),(28,40),(10,320)):
    X=A1[0]+D*math.sin(math.radians(yw)); Q=A1[2]+D*math.cos(math.radians(yw)); ln(P_("Stand",X,Q,yw),"wait .6",*S.tilt(14),"wait .2"); r.real("click",0.1,960,540); g.run("wait .4")
    q=[a.split("=",1)[-1].strip()[:40] for a in ln(Z+"_gate2.transform.parent",Z+"_gate2.transform.position")]; show(D,yw,q)
    if "null" in q[0]: break

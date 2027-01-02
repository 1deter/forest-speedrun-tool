b.clean(r); show("at",me(),"LAND",LAND)
for k in ("DryingRack","FloorHole","PlatformBridge","WallDefensiveReinforcement"):
    show(k,ln(P_("Stand",636,-716,0),"wait .5",P_("Make",k),"wait .6",GH,GH+".transform.position"))
    h=re.search(r"#-?\d+",ln(GH)[0]); show(ln("inspect %s"%h.group(0))[0][-500:] if h else "no ghost"); r.shot("a1-"+k); show(ln(P_("Away")))

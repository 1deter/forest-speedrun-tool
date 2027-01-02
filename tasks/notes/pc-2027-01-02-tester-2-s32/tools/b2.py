# the second run: two platforms, the bridge between them
b.clean(r)
def plats_(r_,o): o["p"]=[up("Platform",X,-745.0,half=2) for X in (636.0,650.0)]; g.run(P_("Stand",648,-752,0),"wait 1.2",*S.tilt(-8))
def bridge_(r_,o):
    global GA
    for X,yw in ((641.3,90),(655.3,270)):
        g.run("tp %.1f 108.9 -738.2 %d"%(X,yw),"wait 1.2")
        if yw==90: ln(P_("Make","PlatformBridge"),"wait .7"); GA="get %s BridgeArchitect"%re.search(r"#-?\d+",ln(GH)[0]).group(0)
        seek((yw,),(50,45,55)); ln("press Fire1 3","wait .5")
    o["b"]=ln(GA+"._anchor2","press Build 3","wait 1",GH); g.run(P_("Stand",648,-752,0),"wait 1.2",*S.tilt(-8))
def bridge2_(r_,o): o["b2"]=ln(P_("Build",648,-738,8),"wait 1.5")
F2="e2e-s32-bridge%s"%time.strftime("%M%S"); BX=(648,-738,10)
O2=S.film(r,F2,[(1.5,plats_,None),(0,SN("plats",*BX),None),(0,bridge_,None),(0,SN("bblue",*BX),None),(0,bridge2_,None),(0,SN("bridge",*BX),None),(0,("wait 0.3",),"end")],state={"hands":True})
show({k:O2.get(k) for k in "p b b2".split()},{k:v["t"] for k,v in O2["lists"].items()},"changed",[b.changed(r,*q) for q in (("plats","bblue"),("bblue","bridge"))])

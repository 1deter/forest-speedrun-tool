# the bridge: from the first platform's top, its east anchor, then the other's west one
def seek(yaws,tilts):
    for yw in yaws:
        for ti in tilts:
            p_=me(); g.run("tp %.2f %.2f %.2f %d"%(p_[0],p_[1]+.05,p_[2],yw),*S.tilt(ti)); q=ln("wait .25",GA+"._tmpAnchor",GA+"._anchor1")
            if "#" in q[1]: show("anchor at yaw",yw,"tilt",ti,q[1:]); return True
    return False
g.run("tp 641.3 109 -738.2 90","wait 1.5"); show("on top",me(),ln(P_("Make","PlatformBridge"),"wait .8",GH)); r.shot("a4-0")
gh=re.search(r"#-?\d+",ln(GH)[0]).group(0); GA="get %s BridgeArchitect"%gh
ok=seek((90,),(20,35,50,5,-5)); r.shot("a4-1"); show(ln("press Fire1 3","wait .6",GA+"._anchor1",GA+"._tmpAnchor"))
ok=seek((90,),(5,0,12,-8,20,2)); r.shot("a4-2"); show(ln("press Fire1 3","wait .6",GA+"._anchor1",GA+"._anchor2")); r.shot("a4-3"); sheet4("a4",["a4-%d"%i for i in range(4)])

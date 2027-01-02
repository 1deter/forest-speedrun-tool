# step 3, control
def seek(yaws,tilts):
    for yw in yaws:
        for ti in tilts:
            p_=me(); g.run("tp %.2f %.2f %.2f %d"%(p_[0],p_[1]+.05,p_[2],yw),*S.tilt(ti)); q=ln("wait .25",GA+"._tmpAnchor",GA+"._anchor1")
            if "#" in q[1]: show("anchor at yaw",yw,"tilt",ti); return True
    return False
def bst(t):
    q=[h for h in ghosts(40)]; hs=[v.split()[0] for v in (l.strip() for l in g.run("find Ghost_Ex_Bridge",errors_ok=True)[0].lines) if v.startswith("#")]
    show(t,[(h[1][-50:],asks(h[0])) for h in q],[(h,ln("get %s BridgeArchitect._initialized"%h)[0][-12:]) for h in hs])
b.clean(r)
for X in (636.0,650.0): up("Platform",X,-745.0,half=2)
g.run(P_("Stand",648,-752,0),"wait 1",*S.tilt(-8))
for X,yw in ((641.3,90),(655.3,270)):
    g.run("tp %.1f 108.9 -738.2 %d"%(X,yw),"wait 1.2")
    if yw==90: ln(P_("Make","PlatformBridge"),"wait .7"); GA="get %s BridgeArchitect"%re.search(r"#-?\d+",ln(GH)[0]).group(0)
    seek((yw,),(50,45,55)); ln("press Fire1 3","wait .5")
show(ln(GA+"._anchor2","press Build 3","wait 1",GH)); g.run(P_("Stand",648,-752,0),"wait 1.2",*S.tilt(-8)); bst("3 placed"); r.shot("t3-a")
# a control: the same bridge placed by hand, no RESTART, the same four calls; what is in after each; then the probe's own Build
def pres(): return [(h[0],h[1][-24:],asks(h[0])[1][2]) for h in ghosts(40) if "Bridge" in h[1]]
def put(t):
    h_=pres()[0][0]; show(t,"before",pres())
    for k_ in range(4): show(t,k_,ln("call %s Craft_Structure.AddIngredient 0"%h_,"wait 0.5")[0][-60:],pres())
put("no RESTART")
show("Build",ln(P_("Build",644.15,-738.31,4),"wait 1.5"),pres())

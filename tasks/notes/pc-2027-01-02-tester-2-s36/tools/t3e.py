# T-2895 step 3: a platform bridge, unfinished, RESTART twice, finished by logs put in, walked on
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
U3="e2e-s36-bridge%s"%time.strftime("%M%S"); yy=nums(g.run("get %s Transform.position"%LP)[0]); x.clock(r).make_state(r,U3,tuple(yy),narrow=True,hands=True)
for i in (1,2): rs(U3); bst("3 RESTART %d"%i); g.run(P_("Stand",648,-752,0),"wait 1",*S.tilt(-8)); r.shot("t3-b%d"%i)
def pres(): return [(h[0],h[1][-24:],asks(h[0])[1][2]) for h in ghosts(40) if "Bridge" in h[1]]
k=r.mark(); read("2 the WATCHed one, before it was taken away") if 0 else None
LG="get %s Inventory.Logs._logs"%LP
g.run("tp 642.5 110.1 -738.3 90","wait 0.6")
for k_ in range(4):
    a_=ln("call %s Inventory.Logs.Lift"%LP,"wait 0.5",LG); show("log",k_,a_[0][-60:],a_[-1][-60:],ln("call %s Craft_Structure.AddIngredient 0"%pres()[0][0],"wait 0.6")[0][-60:],pres())
    if not pres(): break
if pres() and pres()[0][2]==[("78","0")]: show("Build",ln(P_("Build",644.15,-738.31,4),"wait 1.5"))
g.run("wait 1"); show("left",pres(),[v.strip()[:70] for v in g.run("find Ex_BridgeBuilt",errors_ok=True)[0].lines][:3])
g.run(P_("Stand",648,-752,0),"wait 0.8",*S.tilt(-8)); r.shot("t3-c")
g.run("tp 641.3 109.0 -738.2 90","wait 1",*S.tilt(20)); w_=[me()]
for i in range(5): g.run("axis Vertical 1 0.45","wait 0.6"); w_.append(me()); r.shot("t3-d") if i==1 else None
show("walk",w_,errs(k)[:5]); grid("t3",["t3-a","t3-b1","t3-b2","t3-c","t3-d"],box=(.1,.05,.9,.9),cols=3)

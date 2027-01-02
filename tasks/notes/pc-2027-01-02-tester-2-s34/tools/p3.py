# T-2893 step 3: the start state holds an unfinished one, the run finishes it
b.clean(r); MK3=r.mark(); up("WallDefensive",660.0,-712.0,half=3)
yy=nums(g.run(P_("Stand",660,-716.5,0),"wait 1",*S.tilt(5),"get %s Transform.position"%LP)[-1])[1]; show(ln(P_("Make",WDR),"wait 1","press Build 3","wait 1.5")); show(things())
A3="e2e-s34-start%s"%time.strftime("%M%S")
def see(r_,o): g.run(P_("Stand",660,-716.5,0),"wait 0.8",*S.tilt(5))
OC=S.film(r,A3,[(1.0,see,None),(0,SN("sblue",660,-712,5),None),(0,("wait 1.5",),None),(0,fin,None),(0,SN("ssticks",660,-712,5),None),(0,("wait 0.5",),"end")],state={"hands":True},at=(660.0,yy,-716.5))
TC={k:v["t"] for k,v in OC["lists"].items()}; show(TC,OC.get("b"),OC.get("t3"))
S.show(r,A3); b.same(r,OC,["sblue","ssticks"],"from the start state",base=None); ps=[]
for n in TC: g.run(*S.stand(r,TC[n])); r.shot("c-"+n); ps+=["run-"+n,"c-"+n]
g.run(*S.stand(r,TC["sblue"])); r.shot("c-back"); ps.append("c-back")
grid("p3",ps,box=(.1,.1,.9,.95)); x.leave(r); show(errs(MK3)[:6])

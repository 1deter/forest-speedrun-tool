# the big drying rack in a run, and the replay in the same piece
b.clean(r)
def rk0(r_,o): g.run(P_("Stand",636,-716,0),"wait 1",*S.tilt(10)); o["q"]=ln(P_("Make","DryingRack"),"wait .4","set "+GH[4:]+".transform.localPosition 0,1.6,-3","wait .5",P_("Place"),"wait .8")[-2:]
def rk1(r_,o): o["q2"]=ln(P_("Build",636,-712,12),"wait 1.2")
F3="e2e-s32-rack%s"%time.strftime("%M%S"); BX=(637,-707,6)
O3=S.film(r,F3,[(1.2,SN("bare",*BX),None),(0,rk0,None),(0,SN("rblue",*BX),None),(0,rk1,None),(0,SN("rack",*BX),None),(0,("wait 0.3",),"end")],state={"hands":True})
show(O3.get("q"),O3.get("q2"),"changed",[b.changed(r,*q) for q in (("bare","rblue"),("rblue","rack"))])
mk=S.show(r,F3); b.same(r,O3,["bare","rblue","rack"],"big drying rack"); ps=[]
for n in ("rblue","rack"): g.run(*S.stand(r,O3["at"][n]["t"])); r.shot("re-"+n); ps+=["run-"+n,"re-"+n]
x.leave(r); show(errs(mk)); sheet4("b5",ps)

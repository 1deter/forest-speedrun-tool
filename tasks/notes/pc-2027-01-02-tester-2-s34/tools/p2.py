# T-2893 step 2: two walls stand; the run BEGINS with the reinforcement in the hands; placed after 5 s, the next one at once, 3 s at the second wall, put away
grid("front",["ff-carried","ff-blue","ff-blue5","ff-sticks"],box=(.2,.25,.65,.8),w=480); x.leave(r)
b.clean(r); MK2=r.mark(); show(up("WallDefensive",660.0,-712.0,half=3),up("WallDefensive",672.0,-712.0,half=3))
yy=nums(g.run(P_("Stand",660,-716.5,0),"wait 1","get %s Transform.position"%LP)[-1])[1]
def armed(r_,o): o["arm"]=ln(P_("Make",WDR),"wait 0.8",GH); o["hold"]=F.holding(g)
def aim1(r_,o): g.run(P_("Stand",660,-716.5,0),"wait 0.3",*S.tilt(5)); o["a1"]=things(); spent()
def put2(r_,o): o["p"]=ln("press Build 3","wait 0.1",P_("Make",WDR),"wait 1.0",GH); o["g"]=ghosts(); o["a2"]=things(3); o["sp"]=spent()
def second(r_,o): g.run(P_("Stand",672,-716.5,0),"wait 0.4",*S.tilt(5)); g.run("wait 2.5"); o["a3"]=things(3)
def away(r_,o): o["w"]=ln(P_("Away"),"wait 0.8",GH); o["a4"]=things(3); g.run(P_("Stand",660,-716.5,0),"wait 0.8",*S.tilt(5))
A2="e2e-s34-hand%s"%time.strftime("%M%S")
OB=S.film(r,A2,[(1.0,aim1,None),(4.0,SN("held1",660,-712,5),None),(0,put2,None),(0,SN("stood",660,-712,5),None),(0,second,None),(0,SN("held2",672,-712,5),None),(0,away,None),(0,SN("end1",660,-712,5),None),(0,("wait 0.5",),"end")],state={"hands":True},at=(660.0,yy,-716.5),armed=armed)
for k in ("arm","hold","a1","p","g","a2","sp","a3","w","a4"): show(k,OB.get(k))
TB={k:v["t"] for k,v in OB["lists"].items()}; show({k:round(v,2) for k,v in TB.items()},errs(MK2)[:5])

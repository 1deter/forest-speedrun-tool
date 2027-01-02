# the two films' acts (kept for the later pieces) and the first run: a hole in a floor, sticks on a defensive wall
b.clean(r)
def floor_(r_,o): o["floor"]=up("Floor",636.0,-712.0,half=4); g.run(P_("Stand",636,-721.6,0),"wait 1.2",*S.tilt(12))
def hole_(r_,o): o["h"]=ln(P_("Make","FloorHole"),"wait 1","press Build 3","wait 1.5",GH); 
def wall_(r_,o): o["wall"]=up("WallDefensive",660.0,-712.0,half=3); g.run(P_("Stand",660,-716.5,0),"wait 1.2",*S.tilt(5))
def stick_(r_,o): o["s0"]=ln(P_("Make","WallDefensiveReinforcement"),"wait 1","press Build 3","wait 1.5",GH); o["g"]=len(ghosts())
def stick2_(r_,o): o["s1"]=ln(P_("Build",660,-712,4),"wait 1.5")
F1="e2e-s32-hole%s"%time.strftime("%M%S"); SN=b.seen
O1=S.film(r,F1,[(1.5,floor_,None),(0,SN("floor",636,-712,9),None),(0,hole_,None),(0,SN("hole",636,-712,9),None),(0,wall_,None),(0,SN("wall",660,-712,5),None),(0,stick_,None),(0,SN("blue",660,-712,5),None),(0,stick2_,None),(0,SN("sticks",660,-712,5),None),(0,("wait 0.3",),"end")],state={"hands":True})
show({k:v for k,v in O1.items() if k not in("at","lists")}, {k:v["t"] for k,v in O1["lists"].items()}, "changed", [b.changed(r,*q) for q in (("floor","hole"),("wall","blue"),("blue","sticks"))])

import math
L_=(-473.4,-425.1,1082.1); K("0f",0.6); show("panel",vg("_panel"))
lab_=lambda: (vg("_aimLabel.text") or "").strip('"')
def look(px_,py_,pz_):
    dx,dy,dz=L_[0]-px_,L_[1]-py_,L_[2]-pz_; g.run("call %s %.2f,%.2f,%.2f %.1f %.1f"%(vp("_freeCam.Place"),px_,py_,pz_,-math.degrees(math.atan2(dy,math.hypot(dx,dz))),math.degrees(math.atan2(dx,dz))),"wait 0.7")
hit=None
for a_ in range(0,360,45):
    look(L_[0]+14*math.sin(math.radians(a_)),L_[1]+3,L_[2]+14*math.cos(math.radians(a_))); l_=lab_(); show(a_,l_)
    if "HellCorridor" in l_ or ("Collision" in l_ and "Cave_Final" not in l_): hit=a_; break
pic("c3-aim"); show("hit",hit)
if hit is not None:
    mk3=r.mark(); r.real("click",0.1,960,540); g.run("wait 0.9"); pic("c3-hid"); show("hidden",vg("_shapesHidden"),vg("_excludeText"),"aims now",lab_()); show([l[:220] for l in r.said(mk3).splitlines() if "filter" in l])
end()

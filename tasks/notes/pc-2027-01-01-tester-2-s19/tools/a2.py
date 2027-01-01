import math
flt=lambda q:[l.split("] ",1)[-1][:170] for l in r.said(q).splitlines() if "filter" in l.lower()]
rc=lambda x_,y_: r.real("click",0.1,x_,y_,"right")
i=find("a2v","Colliders"); r.real("click",0.1,596,int(i[1]+i[3]/2)); g.run("wait 0.4"); show("colliders",vg("_draw.ShowColliders"))
g.run("tab close","wait 0.6"); q=r.mark(); r.real("click",0.1,960,540); g.run("wait 0.5"); rc(960,540); g.run("wait 0.8"); pic("a2-foot"); show("ON FOOT hidden",vg("_shapesHidden"),"cam",vg("_freeCamOn"),flt(q))
V.page(r,V.WORLD); clk("a2-edit","EDIT"); g.run("wait 0.6"); show("cam",vg("_freeCamOn"),"filter",vg("_filterMode"),"panel",vg("_panel"))
if vg("_panel")=="True": K("0f",0.6)
L_=(-473.4,-425.1,1082.1); lab_=lambda: (vg("_aimLabel.text") or "").strip('"')
hit=None
for a_ in range(0,360,45):
    px_,py_,pz_=L_[0]+14*math.sin(math.radians(a_)),L_[1]+3,L_[2]+14*math.cos(math.radians(a_)); dx,dy,dz=L_[0]-px_,L_[1]-py_,L_[2]-pz_
    g.run("call %s %.2f,%.2f,%.2f %.1f %.1f"%(vp("_freeCam.Place"),px_,py_,pz_,-math.degrees(math.atan2(dy,math.hypot(dx,dz))),math.degrees(math.atan2(dx,dz))),"wait 0.7"); l_=lab_()
    if "HellCorridor" in l_: hit=a_; break
show("hit",hit,lab_(),"hidden",vg("_shapesHidden")); pic("a2-aim")
q=r.mark(); r.real("click",0.1,960,540); g.run("wait 0.8"); pic("a2-m1"); show("MOUSE1 hidden",vg("_shapesHidden"),"aim",lab_(),flt(q))
q=r.mark(); rc(960,540); g.run("wait 0.8"); pic("a2-m2"); show("MOUSE2 hidden",vg("_shapesHidden"),"aim",lab_(),flt(q))
q=r.mark(); K("3c",0.8); pic("a2-win"); show("window",g.run("get %s AnyPanelOpen"%e2e.PLUGIN,errors_ok=True)[0].lines)
for xy in ((960,540),(1700,900)):
    r.real("click",0.1,*xy); g.run("wait 0.5"); rc(*xy); g.run("wait 0.5")
pic("a2-win2"); show("WINDOW hidden",vg("_shapesHidden"),flt(q)); K("3c",0.8); show("aim",lab_(),"cam",vg("_freeCamOn")); end()

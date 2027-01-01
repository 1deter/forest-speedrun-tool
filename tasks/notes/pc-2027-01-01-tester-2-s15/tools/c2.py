import math
L_=(-473.4,-425.1,1082.1); tx=(e2e.CONFIG/"segments"/"website.txt").read_text("utf-8-sig"); q=[float(v) for v in re.search(r"82bcc808d1c3[\s\S]*?spawn\s*=\s*([^\n]+)",tx).group(1).split()]; show("spot",q)
sel0=sel() if "sel" in globals() else None
g.run("call %s %s.BridgeRestart s-82bcc808d1c3"%(e2e.PLUGIN,g.mod("practice")),"wait 4",errors_ok=True,timeout=120); show("at",lp.here(r)); LB=r.shared("lab"); show("lab",LB.loaded(r))
V.page(r,V.WORLD); i=find("c2v","Colliders"); r.real("click",0.1,596,int(i[1]+i[3]/2)); g.run("wait 0.4"); show("colliders",vg("_draw.ShowColliders"))
clk("c2-edit","EDIT"); g.run("wait 1"); show("cam",vg("_freeCamOn"),"filter",vg("_filterMode"))
p0=lp.here(r); dx,dy,dz=L_[0]-p0[0],L_[1]-(p0[1]+1.6),L_[2]-p0[2]; yaw=math.degrees(math.atan2(dx,dz)); pit=-math.degrees(math.atan2(dy,math.hypot(dx,dz))); show("to the box",round(math.dist(L_,p0),1),round(yaw),round(pit))
for k in range(5):
    g.run("call %s %.2f,%.2f,%.2f %.1f %.1f"%(vp("_freeCam.Place"),p0[0],p0[1]+1.6,p0[2],pit,yaw+k*72),"wait 0.9"); show(k,"aim",vg("_aimLabel.text"),"drawn",vg("_shapesHidden"))
pic("c2-aim"); end()

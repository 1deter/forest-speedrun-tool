import math
H=re.search(r"#-?\d+",g.run("type mutantAI 300 max=3")[0].lines[0]).group(0); pos=lambda: e2e.parse_vec(g.get(H,"Transform.position"))
lab_=lambda: (vg("_aimLabel.text") or "").strip('"'); show("cam",vg("_freeCamOn"),vg("_panel"))
def aim_(lead,up=1.9,d=7):
    a=pos(); ta=time.time(); g.run("wait 0.3"); b_=pos(); dt=time.time()-ta; v=[(b_[i]-a[i])/dt for i in range(3)]; t_=[b_[i]+v[i]*lead for i in range(3)]; s_=math.hypot(v[0],v[2]) or 1
    sx,sz=(v[0]/s_,v[2]/s_) if s_>0.3 else (1,0); c_=(t_[0]+sx*d,t_[1]+up+1,t_[2]+sz*d)     # in front of him: he comes at the camera, so he stays in the middle
    dx,dy,dz=t_[0]-c_[0],t_[1]+up-c_[1],t_[2]-c_[2]
    g.run("call %s %.2f,%.2f,%.2f %.1f %.1f"%(vp("_freeCam.Place"),c_[0],c_[1],c_[2],-math.degrees(math.atan2(dy,d)),math.degrees(math.atan2(dx,dz))),"wait 0.25"); return lab_()
done=False; mk3=r.mark()
for k in range(8):
    l_=aim_(0.5); show(k,l_)
    if "reepy" in l_ or "MaleC" in l_:
        r.real("click",0.05,960,540); g.run("wait 0.4"); done=int(vg("_objHides.Count"))>0; show("hidden",vg("_shapesHidden"),vg("_objHides.Count"))
        if done: break
show([l[:200] for l in r.said(mk3).splitlines() if "filter: hid" in l]); pic("c8-hid"); a_=pos(); g.run("wait 5"); show("moved",round(e2e.dist(a_,pos()),1)); aim_(0.3); show("hidden",vg("_shapesHidden"),vg("_objHides.Count"),"aim",lab_()); pic("c8-later"); end()

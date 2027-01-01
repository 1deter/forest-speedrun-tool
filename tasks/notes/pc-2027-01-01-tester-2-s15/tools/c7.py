import math
r.cheats(GodMode=True,NoEnemies=False)
show("colliders",vg("_draw.ShowColliders"))
ls_=[l for l in g.run("type mutantAI 40 max=10",errors_ok=True)[0].lines]; show(ls_[:4]); m_=re.search(r"#-?\d+",next((l for l in ls_ if "creepy" in l),"") or "")
H=m_.group(0); pos=lambda: e2e.parse_vec(g.get(H,"Transform.position"))
V.page(r,V.WORLD); clk("c7-edit","EDIT"); K("0f",0.5); show("cam",vg("_freeCamOn"),"panel",vg("_panel"))
lab_=lambda: (vg("_aimLabel.text") or "").strip('"'); clicks=[]
def aim_(up):
    p0=pos(); c_=(p0[0]+4.5,p0[1]+2.2,p0[2]+1); dx,dy,dz=p0[0]-c_[0],p0[1]+up-c_[1],p0[2]-c_[2]
    g.run("call %s %.2f,%.2f,%.2f %.1f %.1f"%(vp("_freeCam.Place"),c_[0],c_[1],c_[2],-math.degrees(math.atan2(dy,math.hypot(dx,dz))),math.degrees(math.atan2(dx,dz))),"wait 0.35")
    return p0,lab_()
for up_ in (1.2,0.8,1.6,1.0,1.4,0.5):
    p0,l_=aim_(up_); show(up_,l_,[round(v,1) for v in p0])
    if l_ and ("rmsy" in l_.lower() or "mutant" in l_.lower() or "creepy" in l_.lower()): 
        pic("c7-aim"); mk3=r.mark(); aim_(up_); r.real("click",0.1,960,540); g.run("wait 0.6"); show("hidden",vg("_shapesHidden"),vg("_objHides.Count"),[l[:190] for l in r.said(mk3).splitlines() if "filter: hid" in l]); break
pic("c7-hid"); a_=pos(); g.run("wait 5"); aim_(1.2); show("moved",round(e2e.dist(a_,pos()),1),"hidden",vg("_shapesHidden"),vg("_objHides.Count"),"aim",lab_()); pic("c7-later"); end()

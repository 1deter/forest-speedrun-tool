def pl(h): return [float(v) for v in S.PLACE.search("\n".join(g.run("get %s Transform.position"%h)[0].lines)).groups()]
def yaw(p,q): return math.degrees(math.atan2(q[0]-p[0],q[2]-p[2]))%360
def look(p,q,pitch=None,w=0.3):
    d=math.hypot(q[0]-p[0],q[2]-p[2]); pt=math.degrees(math.atan2(p[1]+.7-q[1],d)) if pitch is None else pitch; g.run("tp %.2f %.2f %.2f %.0f"%(p[0],p[1],p[2],yaw(p,q)),*S.tilt(pt),"wait %g"%w)
def val(h,f): a=g.run("get %s %s"%(h,f),errors_ok=True)[0]; return a.error[:60] if a.error else " ".join(a.lines).split("=",1)[-1].strip()[:60]
# T-1258: a film in which a bird comes down by itself. Nothing of the bird is touched
def bst(h): return [val(h,"lb_Bird."+f).split(" ")[0] for f in ("flying","landing","perched","onGround")]
LB={"tr":[]}
def land(r_,out):
    ME=me(); end=time.time()+55; cur_=None; shot=None
    def el(): return S.number(g.run(S.elapsed(r))[0])
    while time.time()<end:
        N=S.nearest(r,"lb_Bird",30)
        if not N: g.run("wait 0.4"); continue
        st=[(h,a,bst(h)) for h,a in N[:3]]
        dn=[q for q in st if q[2][1]=="True" or (q[2][0]=="True" and cur_ and cur_.get(q[0],q[1][1])-q[1][1]>0.25 and q[1][1]-ME[1]<9)]
        cur_={h:a[1] for h,a in N}
        LB["tr"].append((el(),[(h,[round(v,1) for v in a],s_) for h,a,s_ in st]))
        if dn:
            h,a,s_=dn[0]; look(ME,a,None,0.02); k_=len(LB.get("try",[])); S.moment(r,out,"air%d"%k_); A_={"h":h,"name":val(h,"GameObject.name"),"air":[el(),pl(h),bst(h)]}
            t1=time.time()+8
            while time.time()<t1 and val(h,"lb_Bird.onGround")[:4]!="True": g.run("wait 0.1")
            A_["ground"]=[el(),pl(h),bst(h)]; look(ME,pl(h),None,0.9); S.moment(r,out,"down%d"%k_); A_["down"]=[el(),pl(h),bst(h)]; LB.setdefault("try",[]).append(A_)
            if A_["ground"][2][3]=="True" and math.dist(A_["down"][1],A_["ground"][1])<4 and A_["down"][2][3]=="True": LB["ok"]=A_; g.run("wait 3"); return
        g.run("wait 0.05")
g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true"); b.clean(r)
def go(r_,out): g.run("tp 640 95.1 -660 0","wait 3")
OO=S.film(r,"e2e-s29-bird",[(1.5,go,None),(0,land,None),(0,("wait 0.5",),"end")],state={"hands":True})
show("readings",len(LB["tr"]),LB["tr"][-3:]); show("tries",LB.get("try")); show("ok",LB.get("ok")); show({k:v["t"] for k,v in OO["at"].items()})

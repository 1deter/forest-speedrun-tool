# T-1589: a raft on the water, hit by the script until its logs lie crooked (no axe stroke of his reaches it: r1a, r2, r3), left still 5 s, then steered, left again
r.step="s38r4"; b.clean(r); SID="e2e-s38-raft2"; R={}; EX='"Raft"'
def pos(): q=[z for z in rafts() if e2e.dist(z[1],SEA)<120]; return q[0] if q else (None,None)
def see(n):
    def act(r,out): h,p=pos(); R.setdefault("way",[]).append((n,p)); b.seen(n,p[0],p[2],7)(r,out)
    return act
def launch(r,out):
    raft(); h,p=pos(); out["made"]=sorted({t.mesh for t in b.drawn(r,"raft-made",p[0],p[2],7) or [] if t.sort!="skinned"}); q=[float(v) for v in S.PLACE.search("\n".join(g.run("get %s RaftPush._driverPos.position"%h)[0].lines)).groups()]; g.run("tp %.2f %.2f %.2f 0"%(q[0],q[1]+1.6,q[2]),"wait 1.5")
def hp(): _,p=pos(); f=b.of(r,"BuildingHealth",p[0],p[2],8); return S.number(g.run("get %s BuildingHealth.Hp"%f[0][0],errors_ok=True)[0]) if f else None
def blow(r,out):
    w=hp(); _,p=pos(); b.drawn(r,"run-q",p[0],p[2],7)
    for i in range(12):
        g.run(P_("Use",p[0],p[2],7,r.folder/"raft-use.log"),"wait .3",errors_ok=True)
        if i>=3: b.drawn(r,"run-q%d"%i,p[0],p[2],7)
        if i>=3 and b.changed(r,"q","q%d"%i)>=8: break
    show("the script's hits",i+1,"health",w,"->",hp()); g.run("wait .6")
def steer(r,out): h,_=pos(); g.run("call %s RaftPush.GrabEnter"%h,"press Take 3","wait 1.5","axis Horizontal 1 1.2","hold Fire1 6","wait 6.5",errors_ok=True,timeout=60)
out=S.film(r,SID,[(1.5,launch,None),(0,see("floats"),None),(0,blow,None),(0,see("hit"),None),(0,("wait 5",),None),(0,see("still"),None),(0,steer,"steers"),(0,see("steered"),None),(0,("press Take 3","wait 1.2"),None),(0,see("left"),None),(0,("wait .5",),"end")],state={"hands":True})
NN=("floats","hit","still","steered","left"); show(R["way"]); show("lean in the run",[(x_,y_,b.changed(r,x_,y_)) for x_,y_ in zip(NN,NN[1:])])
own=lambda t: t.sort not in("skinned","particles") and t.mesh in out["made"] and not re.search("BillBoard",t.mesh+t.mats)
mk=S.show(r,SID); b.same(r,out,NN,"a raft hit, left still, then steered",only=own); S.beside(r,out,("floats","hit","still","steers","steered","left"),"one raft, under the runner",crop=None); S.over(r,mk); show(errs(mk)[:4])
def sheet2(names,o,tag="replay"):
    im=Image.new("RGB",(len(names)*330,480))
    for i,n in enumerate(names):
        for j,t in enumerate(("run",tag)):
            a=Image.open(r.folder/("%s-%s.png"%(t,n))).convert("RGB"); w,h=a.size; im.paste(a.crop((int(w*.15),int(h*.05),int(w*.85),int(h*.95))).resize((330,240)),(i*330,j*240))
    im.save("C:/ForestCopies/%s.jpg"%o,quality=85)
sheet2(("floats","hit","still","steers","steered","left"),"s38-r4")

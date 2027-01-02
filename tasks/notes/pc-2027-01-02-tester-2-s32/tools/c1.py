# the missing outline: what the blueprint is in the scene and what the recorder holds of it, in the run, unfinished
SWT="static:ForestOverlay.Game.SceneWatch"
def dump(word,kids=4):
    o=[]; f=[l.strip()[:170] for l in g.run("find "+word,errors_ok=True)[0].lines if "#-" in l]; o.append(("find",f[:6]))
    for l in f[:3]:
        h=l.split()[0]; i=[q[:260] for q in g.run("inspect "+h,errors_ok=True)[0].lines]; o.append((h,i[:14]))
    return o
def rend(h,n=4,deep=0):
    """the first drawn children under the handle"""
    o=[]
    for k in range(3):
        q=ln(*["get %s Transform.GetChild"%h]) if 0 else None
    return o
def things():
    n=int(S.value(g.run("get %s Things.Count"%SWT)[0])); o=[("Things",n)]
    for i in (n-2,n-1): o.append((i,ln(*["get %s Things[%d].%s"%(SWT,i,k) for k in ("Root","Ones.Count","Kept.Name","Kept.Whole")])))
    return o
b.clean(r); MKP=[0]
def c_wall(r_,o): wall_(r_,o); MKP[0]=r.mark(); o["before"]=things()
def c_blue(r_,o): stick_(r_,o); o["dump"]=dump("Reinforcement"); o["things"]=things(); o["kids"]=dump("WallChunkGhost"); o["things5"]=(g.run("wait 5") and things())
F4="e2e-s32-outline%s"%time.strftime("%M%S")
O4=S.film(r,F4,[(1.2,c_wall,None),(0,c_blue,None),(0,SN("blue",660,-712,5),None),(0,stick2_,None),(0,("wait 1",),"end")],state={"hands":True})
for k in ("before","dump","things","kids","things5"): show(k,*(O4[k] if k!="before" else [O4[k]]))
x.watch(r,F4); g.run("wait 1"); x.leave(r); show([l[21:300] for l in r.said(MKP[0]).splitlines() if re.search(r"Replay( buildings)?:",l)])
print(raw(F4)[:1]); RW=[l for l in raw(F4) if "einforce" in l or "WallChunkGhost" in l]; show("lines",len(RW),[l[:200] for l in RW[:8]])

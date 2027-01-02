# step 3: played on, x1 and x0.25: the alpha of four marks by real time; then out (step 5)
def wave(lines,sec):
    w=[]; z=time.time()
    while time.time()-z<sec:
        q=g.run(*(["get static:UnityEngine.Time realtimeSinceStartup"]+lines+["wait 0.05"])*6,errors_ok=True,timeout=30); k_=len(lines)+2
        for i in range(0,len(q),k_): w.append((float(S.value(q[i])),[float(S.value(c)) if not c.error else None for c in q[i+1:i+1+len(lines)]]))
    return w
def period(w,j):
    """seconds between turning points, and how many"""
    v=[(a,c[j]) for a,c in w if c[j] is not None]; t=[]; up_=None
    for (a,p_),(a2,p2) in zip(v,v[1:]):
        if abs(p2-p_)<1e-4: continue
        u_=p2>p_
        if up_ is not None and u_!=up_: t.append(a)
        up_=u_
    return (round(min(c for _,c in v),2),round(max(c for _,c in v),2),"turns",len(t),"mean gap s",round((t[-1]-t[0])/(len(t)-1),2) if len(t)>1 else None) if v else None
IDX=(0,6,8,11); LN4=["get %s._blinks[%d].value"%(DS,k) for k in IDX]
for sp,sec in ((1,5),(0.25,12)):
    g.run(*S.stand(r,low-1)); g.run(*(["call %s._clock.Slower"%RC]*(0 if sp==1 else 2)),"call %s._clock.TogglePause"%RC,"wait 0.3")
    wv=wave(LN4,sec); show("x",sp,"clock",x.get(r,"_clock.T"),"speed",x.get(r,"_clock.Speed"),"scale",g.get("static:UnityEngine.Time","timeScale"),[(BN[k],period(wv,j)) for j,k in enumerate(IDX)]); S.hold(r)
g.run(*["call %s._clock.Faster"%RC]*2,*S.stand(r,low)); still("s-again",1)
x.leave(r)
g.run("set static:Cheats GodMode false","set player PlayerStats.Fullness 0.1","set player PlayerStats.Thirst 0.9","set player PlayerStats.Health 15","wait 1")
HG="static:TheForest.Utils.Scene HudGui."
b("get "+HG+"StomachOutline","get "+HG+"StomachOutline.TweenAlpha.value","get "+HG+"StomachOutline.activeInHierarchy")
OW=["get "+HG+n+".TweenAlpha.value" for n in ("StomachOutline","HealthBarOutline","ThirstOutline")]
wv=wave(OW,5); show("own",[period(wv,j) for j in range(3)])
ow=[]
for i in range(3): r.shot("own-%d"%i); ow.append(Image.open(r.folder/("own-%d.png"%i)).convert("RGB").crop((1560,840,1900,1080))); g.run("wait 0.35")
show("own dial's pictures differ by",[max(e_[1] for e_ in ImageChops.difference(ow[0],c).getextrema()) for c in ow[1:]]); ow[0].save(r.folder/"own-c.png")
g.run("set player PlayerStats.Fullness 1","set player PlayerStats.Thirst 0","set player PlayerStats.Health 100","set static:Cheats GodMode true"); show("log",errs(mk))

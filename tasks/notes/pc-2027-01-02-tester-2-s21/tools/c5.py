# T-1214: when does the glider really leave his hands in the run, and when in the replay? GH = the glider in the hands
m39=r.shared(P39); YW=x.first(r).Y; GA="player PlayerHangGliderAction"; AN="static:TheForest.Utils.LocalPlayer AnimControl."
hl=lambda: [S.number(g.run(S.elapsed(r))[0])]+[(q.error or S.value(q)) for q in g.run("get %sflyingGlider"%AN,"get %sholdingGlider"%AN,"get %s.gliderHeld.activeInHierarchy"%"player PlayerHangGliderAction",errors_ok=True)]
def setup(r):
    BB.must(r,"HangGlider",*m39.PLOT,back=8); f=x.first(r); return ["tp %.2f %.2f %.2f 270"%(f.X,f.Y+.2,f.Z),"wait 1"]
def act(r,out):
    BB.call(r,"activateHangGlider",*m39.PLOT,"SendPickupGlider",within=9); g.run("wait 1.5","tp 660 %.1f -730 270"%(YW+45)); h=[]; z=time.time(); shot=False
    while time.time()-z<9:
        v=hl(); h.append(v)
        if h[-1][1]=="False" and any(q[1]=="True" for q in h) and not shot: shot=True; S.moment(r,out,"landed")
        if shot and len([1 for q in h if q[1]=="False"])>14 and "drop" not in out: out["drop"]=S.number(g.run(S.elapsed(r))[0]); g.run("press Drop")
        g.run("wait 0.05")
    S.moment(r,out,"dropped"); out["hands"]=h
BB.clean(r); og=S.film(r,"t1214-glider",[(1.5,act,None),(0,("wait 0.5",),"end")],state={"hands":True,"prepare":setup})
ch=[og["hands"][0]]+[c for a,c in zip(og["hands"],og["hands"][1:]) if a[1:]!=c[1:]]; show("run: clock, flies, holds, in the hands; only the changes",ch,"drop pressed",og.get("drop"),{k:round(v["t"],2) for k,v in og["at"].items()})
mk=S.show(r,"t1214-glider"); S.view(r,"ThirdPerson"); L_=og["at"]["landed"]["t"]; D_=og.get("drop") or L_+2
for n,t in (("g-landed",L_),("g-before",D_-0.15),("g-after",D_+0.6),("g-later",og["at"]["dropped"]["t"])): g.run(*S.stand(r,t),"wait 0.5"); show(n,t,r.shot(n))
x.leave(r); BB.clean(r); show(errs(mk))

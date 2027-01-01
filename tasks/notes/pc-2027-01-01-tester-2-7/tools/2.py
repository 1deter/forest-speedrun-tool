# T-2276 1 to 4: the book's opening and closing read frame by frame in a run, then in its replay at 75 and 95
SID="e2e-7-book"; L_=R28.LENS; PR=R28.PREFERENCE; RC=S.runner(r); RL="get %s._replayCam.Camera.fieldOfView"%RC; RT="get %s._clock.T"%RC
def rd(act,key):
    def go(r,out):
        b_=g.run(act,*([S.elapsed(r),L_ if L_.startswith("get ") else "get "+L_]*130),timeout=60)[1:]
        out.setdefault("fov",{})[key]=[(round(S.number(b_[i]),3),round(S.number(b_[i+1]),2)) for i in range(0,260,2)]
    return go
out=S.film(r,SID,[(1.5,None,"walks"),(3,rd("call %s Create.OpenBook"%S.ME,"open"),"book"),(7,rd("call %s Create.CloseTheBook false"%S.ME,"close"),"shut")],state={"hands":True},more=(L_,))
def moves(v): return [v[i] for i in range(len(v)) if (i and abs(v[i][1]-v[i-1][1])>.005) or (i+1<len(v) and abs(v[i][1]-v[i+1][1])>.005)]
span={}
for k in ("open","close"): q=moves(out["fov"][k]); span[k]=(q[0][0],q[-1][0]); show("run",k,span[k],q[::max(1,len(q)//12)])
def slow(k):
    a,z=span[k]; sec=(z-a+.3)/0.1; res=[]
    g.run(*S.stand(r,a-.15),"set %s._clock.SpeedIndex 0"%RC,"call %s._clock.TogglePause"%RC); e=time.time()+sec+1
    while time.time()<e:
        b_=g.run(*([RT,RL]*60),timeout=60); res+=[(round(S.number(b_[i]),3),round(S.number(b_[i+1]),2)) for i in range(0,120,2)]
    S.hold(r); return res
r.undo("set %s Fov 95"%PR,"set %s 95"%L_)
for own in (75,95):
    g.run("set %s Fov %d"%(PR,own),"set %s %d"%(L_,own),"wait 0.5"); S.show(r,SID)
    for k in ("open","close"):
        v=slow(k); q=moves(v); f=[p[1] for p in v]; d=[y-x_ for x_,y in zip(f,f[1:])]
        show(own,k,"reads",len(v),"clock",v[0][0],v[-1][0],"speed",S.number(g.run("get %s._clock.Speed"%RC)[0]),"min",min(f),"max",max(f),"rises",sum(t>.005 for t in d),"falls",sum(t<-.005 for t in d),"moves",(q[0][0],q[-1][0]) if q else None,q[::max(1,len(q)//10)])
    if own==75:
        for k in ("open","close"):
            a,z=span[k]; o=[]
            for i in range(9): o.append(round(S.number(g.run("set %s._clock.T %.3f"%(RC,a+(z-a)*i/8),"wait 0.12",RL)[-1]),2))
            g.run("set %s._clock.T 1"%RC,"wait 0.2"); j=S.number(g.run("set %s._clock.T %.3f"%(RC,(a+z)/2),"wait 0.12",RL)[-1]); show("4 stepped",k,o,"jump to the middle",j)
    if own==95: S.beside(r,out,("book","shut"),"own 95",tag="own95")
    S.lib(r).leave(r)
g.run("set %s Fov 95"%PR,"set %s 95"%L_,"wait 0.5"); show("own",g.get(*L_.split(" ")),R28.options(r).fov(r))

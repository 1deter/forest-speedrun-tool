"""T-1626 2, 3, 4, 8: the replay camera against the run's, by phase; paused at each sample, then played at 1x"""
from b27 import *
from s7w import vec,num,sub,ln,CAM_RUN
def smp(R,n,pre=(),gap=.03,rep=False):
    ck="get %s %s.T"%(P,R.c) if rep else R.T.clock(); cam="get %s %s._replayCam.Camera.transform.position"%(P,R.S.M) if rep else CAM_RUN
    L=list(pre)
    for k in range(n): L+=[ck,cam,ck]+(["wait %s"%gap] if gap else [])
    r=[b for b in R.do(*L,timeout=60) if b.cmd in(ck,cam)]; return [((num(r[3*k])+num(r[3*k+2]))/2,vec(r[3*k+1])) for k in range(n)]
def along(a,b,d):
    """offset of the replay (b) from the run (a): along the way, across, up"""
    o=sub(b,a); h=(d[0]**2+d[2]**2)**.5
    if h<1e-3: return 0,(o[0]**2+o[2]**2)**.5,o[1]
    return (o[0]*d[0]+o[2]*d[2])/h,(o[0]*d[2]-o[2]*d[0])/h,o[1]
def lerp(s,t):
    for (a,p),(b,q) in zip(s,s[1:]):
        if a<=t<=b: u=(t-a)/max(b-a,1e-6); return tuple(x+(y-x)*u for x,y in zip(p,q)),sub(q,p)
def judge(name,run,pairs,how):
    v=[]
    for t,c in pairs:
        w=lerp(run,t)
        if w: v.append((ln(sub(c,w[0])),)+along(w[0],c,w[1]))
    if not v: print("  ",name,how,"none"); return
    d=sorted(x[0] for x in v); m=lambda i:sum(x[i] for x in v)/len(v)
    print("   %-9s%-7s n %2d off median %.3f most %.3f | mean along %+.3f across %+.3f up %+.3f"%(name,how,len(v),d[len(d)//2],d[-1],m(1),m(2),m(3)),flush=True)
def playback(R,ph):
    for name,run in ph:
        s=[]
        for t in range(0,len(run),max(1,len(run)//12)):
            r=R.do("set %s %s.Paused true"%(P,R.c),"set %s %s.T %.4f"%(P,R.c,run[t][0]),"set %s %s._camSnap true"%(P,R.S.M),"wait .15","get %s %s._replayCam.Camera.transform.position"%(P,R.S.M)); s.append((run[t][0],vec(r[-1])))
        judge(name,run,s,"paused")
        q=smp(R,45,["set %s %s.T %.4f"%(P,R.c,run[0][0]-.1),"set %s %s._camSnap true"%(P,R.S.M),"wait .3","set %s %s.Paused false"%(P,R.c)],.02,True); judge(name,run,q,"1x")
if __name__=="__main__":
    with Session("cam4",["LogCabin"]) as S:
        T=S.T; x0,_,z0=G.pos(); T.spread(); layout(T,{"cabin":"LogCabin"}); T.spot(); R=Rec(S,None); put(R,"cabin","LogCabin"); cx,cz=T.plots["cabin"]
        R.begin(); ph=[]; at=lambda yaw: R.do(probe("Stand",T.centre[0],T.centre[1],yaw),"wait 1.2")
        at(0); ph.append(("walk",smp(R,30,["axis Vertical .4 1.6","wait .4"])))
        at(270); ph.append(("run",smp(R,40,["press Run 200","axis Vertical 1 2.8","wait .5"]))); R.do("wait .6")
        at(315); ph.append(("curve",smp(R,40,["press Run 200","axis Vertical 1 2.8",'axis "Mouse X" 1 2.6',"wait .4"]))); R.do("wait .6","shot run_curve")
        at(270); ph.append(("jump",smp(R,40,["axis Vertical .8 1.8","wait .3","press Jump 3"]))); R.do("wait .8")
        R.do("tp %.2f %.2f %.2f 180"%(cx,G.pos()[1]+14,cz),"wait 2"); y=G.pos()[1]; print("  on the roof at",G.pos()); ph.append(("ledge",smp(R,60,["axis Vertical 1 3","wait .1"],.04))); print("  below",G.pos(),"fell",y-G.pos()[1])
        R.do("press Fire1 5","wait .5"); R.finish()
        for n,s in ph: print("   %-6s moved %.1f m in %.2f s"%(n,ln(sub(s[-1][1],s[0][1])),s[-1][0]-s[0][0]))
        playback(R,ph); c=dict(ph)["curve"]; t=c[0][0]
        R.do("set %s %s._camView ThirdPerson"%(P,S.M),"wait .3")
        L=["set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,t-.4),"set %s %s._camSnap true"%(P,S.M),"wait .6","set %s %s.Paused false"%(P,R.c)]
        for k in range(8): L+=["wait .1","shot third%02d"%k]
        R.do(*L); shots(R.f,["third%02d"%k for k in range(8)]); sheet(R,"third",8)
        T.stop(); logs(); print(S.f)

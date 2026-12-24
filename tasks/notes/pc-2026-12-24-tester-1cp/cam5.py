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
    with Session("cam5",[]) as S:
        T=S.T; x,_,z=G.pos(); T.centre=T.gate=(round(x),round(z)); T.width={}; T.plots={}; T.spot(); R=Rec(S,None)
        def at(yaw): R.do(probe("Stand",T.centre[0],T.centre[1],yaw),"wait 1")
        best=[]
        for yaw in range(0,360,45):
            at(yaw); a=G.pos(); R.do("axis Vertical 1 1.5","press Run 200","wait 1.7"); b=G.pos(); best.append((round(((a[0]-b[0])**2+(a[2]-b[2])**2)**.5,1),yaw))
        best.sort(reverse=True); print("  free ways",best); w=[y for _,y in best]
        R.begin(); ph=[]
        at(w[0]); ph.append(("run",smp(R,40,["axis Vertical 1 2.8","press Run 400","wait .5"]))); R.do("wait .6")
        at(w[0]); ph.append(("curve",smp(R,40,["axis Vertical 1 2.8","press Run 400",'axis "Mouse X" .35 2.6',"wait .4"]))); R.do("wait .6")
        at(w[1]); ph.append(("runjump",smp(R,40,["axis Vertical 1 2.4","press Run 400","wait .4","press Jump 3"]))); R.do("wait .8")
        R.do("call static:TheForest.Utils.LocalPlayer Inventory.Equip 80 false","wait 1.5",R.T.clock()); 
        r=R.do(R.T.clock(),"press Fire1","wait .45","shot run_swing","wait .8"); sw=num(r[0]); R.finish()
        for n,s in ph: print("   %-8s moved %.1f m in %.2f s"%(n,ln(sub(s[-1][1],s[0][1])),s[-1][0]-s[0][0]))
        playback(R,ph); c=dict(ph)["curve"]; t=c[0][0]
        R.do("set %s %s._camView ThirdPerson"%(P,S.M),"wait .3")
        n=0
        for t0 in (t,sw):
            L=["set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,t0),"set %s %s._camSnap true"%(P,S.M),"wait .6","set %s %s.Paused false"%(P,R.c)]
            for k in range(4): L+=["wait .1","shot third%02d"%(n+k)]
            R.do(*L); n+=4
        shots(R.f,["third%02d"%k for k in range(8)]); sheet(R,"third",8); shots(R.f,["run_swing"])
        fs=sorted((e2e.CONFIG/"runs").glob("e2e-blueprints*/*")); print([(q.name,q.stat().st_size) for q in fs][-3:]); import shutil; [shutil.copy(q,S.f) for q in fs]
        for l in open(e2e.LOG,encoding="utf-8",errors="replace").read().splitlines()[-600:]:
            if "Replay camera: on" in l or "xception" in l: print("  LOG",l[:420])
        T.stop(); print(S.f)

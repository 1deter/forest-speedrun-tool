"""T-1588.md 23, second half: a fire lit on a floating raft, sailed on, broken as the raft stays; run and replay side by side"""
from b27 import *
from b23 import dens,line,nearest
from look import *
from s7w import vec,num,sub,ln
def step(*a): print("  ",*a,flush=True)
with Session("r23",["Fire"]) as S:
    T=S.T; T.centre=T.gate=(690,-425); T.width={}; T.plots={}; T.spot(); R=Rec(S,None); R.begin()
    R.do("tp 690 44 -320 0","wait 1.2",probe("Make","Raft"),"wait .5",probe("Place"),"wait .3",probe("Build",690,-320,24),"wait 2")
    o,p=near("RaftPush",690,-306,24)[0]; root=re.search(r"(#-?\d+)",R.do("get %s RaftPush._raft"%o)[0].lines[0]).group(1); pos=lambda: vec(R.do("get %s Transform.position"%root)[0]); c=pos(); step("raft",root,c)
    seat=vec(R.do("get %s RaftPush._driverPos.position"%o)[0]); step("seat",seat)
    R.do("tp %.2f %.2f %.2f 0"%(seat[0],seat[1]+1.6,seat[2]-.3),"wait 1.2"); c=pos(); me=G.pos(); step("me",me,"raft",c)
    away=(2*c[0]-me[0],2*c[2]-me[2]); 
    r=R.do(probe("Make","Fire"),"wait .6",probe("Aim",c[0],c[2],4),"wait .3","shot aim",probe("Place"),"wait .5",probe("Build",c[0],c[2],8),"wait 1.2","shot built"); [step(b.cmd[-60:],(b.error or said(b))[:140]) for b in r if "Probe" in b.cmd or "~" in b.cmd or "call" in b.cmd]
    shots(R.f,["aim","built"]); f=near("Fire2",c[0],c[2],8); step("fires",f)
    if not f: raise SystemExit("no fire")
    h=f[0][0]; step("parent",[b.lines[:1] for b in R.do("get %s Transform.root.name"%h,"get %s Transform.localPosition"%h)])
    R.do("call %s Fire2.Action_LightFire"%h,"wait 5"); fp=lambda: vec(R.do("get %s Transform.position"%h)[0]); a0=fp(); smp=[]
    def at(n,*pre):
        q=fp(); f_=R.f/("%s.run.txt"%n); r=R.do(*pre,T.clock(),"get %s Transform.position"%h,probe("Drawn",q[0],q[2],14,f_),"shot run_"+n,"wait .1"); ck=[b for b in r if "Elapsed" in b.cmd][-1]; w=[b for b in r if b.cmd=="get %s Transform.position"%h][-1]; smp.append((n,num(ck),vec(w),f_)); step(n,"%.2f"%smp[-1][1],smp[-1][2])
    at("lit")
    for k in range(3): at("sail%d"%k,*(["set %s Rigidbody.velocity 0,0,3"%root,"wait .3"]*5))
    R.do("set %s Rigidbody.velocity 0,0,0"%root,"wait 2"); b0=fp(); step("sailed %.1f m"%ln(sub(b0,a0))); at("still","wait 1")
    b=nearest("BuildingHealth",b0,2) or nearest("BuildingHealthChunk",b0,2); step("break",b)
    s=dens(R,"brk",b0[0],b0[2],14,b,26); t0=s[0][0]-.05; t0r=s[0][0]; R.do("shot run_after","wait .1"); R.finish()
    M=S.M; tp=lambda x: R.do("set %s %s.Paused true"%(P,R.c),"set %s %s.T %.3f"%(P,R.c,x),"set %s %s._camSnap true"%(P,M),"wait .7")
    def fires(l,p,r=1.6): return fl([t for t in l if ((t.p[0]-p[0])**2+(t.p[2]-p[2])**2)**.5<r])
    for n,tm,p_,f_ in smp:
        tp(tm); g=R.f/(n+".rep.txt"); R.do(probe("Drawn",p_[0],p_[2],14,g),"shot rep_"+n,"wait .1")
        A,B=[ab.things(x.read_text(encoding="utf-8")) for x in(f_,g)]; step(n,"at the fire run",fires(A,p_),"replay",fires(B,p_),"| whole raft run",fl(A),"replay",fl(B),"| logs",[len([t for t in X if "Fire" in t.root or t.mesh=="default"]) for X in(A,B)])
        # where the start was: nothing left burning over the water
        if n=="still": g2=R.f/"start.rep.txt"; R.do(probe("Drawn",a0[0],a0[2],3,g2)); step("at the place it was lit, replay:",fl(ab.things(g2.read_text(encoding="utf-8"))))
    q=play(R,t0-.6,b0[0],b0[2],14,40,.08,"brk",False); step("run   ",line(s,b0,t0,1.8)); step("replay",line(q,b0,t0,1.8))
    tp(t0+5); R.do("shot rep_after","wait .1"); R.do("set %s %s._camView ThirdPerson"%(P,M)); tp(smp[2][1]); R.do("shot third","wait .1")
    n=[x[0] for x in smp]+["after"]; shots(R.f,["run_"+x for x in n]+["rep_"+x for x in n]+["third"])
    from PIL import Image
    w,h_=480,270; o=Image.new("RGB",(2*w,len(n)*h_)); [o.paste(Image.open(R.f/("%s_%s.png"%(p,x))).convert("RGB").resize((w,h_)),(j*w,i*h_)) for i,x in enumerate(n) for j,p in enumerate(("run","rep"))]; o.save(R.f/"r23.jpg",quality=84)
    T.stop(); print(S.f)

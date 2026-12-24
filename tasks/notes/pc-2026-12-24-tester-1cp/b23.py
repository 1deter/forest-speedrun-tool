"""T-1588.md 23 to 26 on land, two sets; run and replay side by side as changes of (flames, smoke, lights) at the place"""
from b27 import *
from look import *
SET=sys.argv[1] if sys.argv[1] in "ab" else "a"
WANT={"a":{"f1":"Fire","effS":"EffigySmall","effH":"EffigyHead"},"b":{"pre":"Fire","skull":"SkullLight","out":"Fire","noose":"TrapRope","load":"Fire"}}[SET]
def at_(l,p,r=1.3): return [t for t in l if t.root!="" and ((t.p[0]-p[0])**2+(t.p[2]-p[2])**2)**.5<r]
def dens(R,label,x,z,rad,lines,n=26,gap=.05):
    L=list(lines)
    for k in range(n): L+=["wait %s"%(gap if k<22 else .8),R.T.clock(),probe("Drawn",x,z,rad,R.f/("%s_%d.run.txt"%(label,k)))]
    r=R.do(*L); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if b.cmd.startswith("get ") and "Elapsed" in b.cmd]
    return [(v,ab.things((R.f/("%s_%d.run.txt"%(label,k))).read_text(encoding="utf-8"))) for k,v in enumerate(c)]
def line(s,p,t0,r=1.3):
    o=[];last=None
    for c,l in s:
        v=fl(at_(l,p,r))
        if v!=last: o.append("%+.2f %s"%(c-t0,v)); last=v
    return " | ".join(o)+" | end %+.2f"%(s[-1][0]-t0)
def fire(x,z,rad): return near("Fire2",x,z,rad)
def nearest(name,p,rad):
    b=sorted(near(name,p[0],p[2],rad),key=lambda q:e2e.dist(q[1],p)); return ["call %s %s.Collapse %.2f,%.2f,%.2f"%((h,name)+tuple(q)) for h,q in b[:1]]
if __name__=="__main__":
    with Session("b23"+SET,sorted(set(WANT.values()))) as S:
        T=S.T; T.spread(); layout(T,WANT); T.spot(); R=Rec(S,None); ev=[]; val=lambda *l:[" ".join(b.lines or [str(b.error)])[-90:] for b in R.do(*l,quiet=True)]
        def stand(a): x,z=T.plots[a]; w=T.width[a]; R.do(probe("Stand",x,z-w/2-3,0),"wait .7"); return x,z,max(8,w/2+4)
        def lit(a):
            x,z,r=stand(a); h,p=fire(x,z,4)[0]; R.do("call %s Fire2.Action_LightFire"%h,"wait 5.5"); return h,p,x,z,r
        def brk(a,p,x,z,r,note=""):
            c=nearest("BuildingHealth",p,4) or nearest("BuildingHealthChunk",p,4); print("  ",a,c,flush=True); s=dens(R,a,x,z,r,c); ev.append((a,p,x,z,r,s,note))
        if SET=="b":
            for a in("pre","skull"): put(R,a,WANT[a])
            pre=lit("pre"); R.do("capture t1630pre","waitidle 30","wait 1")
        R.begin()
        if SET=="a":
            T.plots["f2"]=(T.plots["f1"][0]+2.5,T.plots["f1"][1]); T.width["f2"]=T.width["f1"]
            put(R,"f1","Fire"); put(R,"f2","Fire"); x,z,r=stand("f1"); fs=sorted(fire(x,z,4),key=lambda q:q[1][0]); print("fires",fs)
            for h,p in fs: R.do("call %s Fire2.Action_LightFire"%h)
            R.do("wait 5.5"); brk("f1",fs[0][1],x,z,r); other=fs[1][1]
            for a in("effS","effH"):
                put(R,a,WANT[a]); x,z,r=stand(a); R.do(probe("Use",x,z,5,R.f/(a+".log")),"wait 2"); print("  ",a,(R.f/(a+".log")).read_text()[:300])
                q=near("BuildingHealth",x,z,3) or [(0,(x,G.pos()[1],z))]; brk(a,q[0][1],x,z,r)
        else:
            h,p,x,z,r=pre; stand("pre"); brk("pre",p,x,z,r)
            x,z,r=stand("skull"); q=near("BuildingHealth",x,z,3)[0][1]; brk("skull",q,x,z,r)
            put(R,"out","Fire"); h,p,x,z,r=lit("out"); s=dens(R,"outA",x,z,r,["set %s Fire2.Fuel 0.3"%h],40); ev.append(("outA",p,x,z,r,s,"")); print("   lit after fuel out:",val("get %s Fire2.Lit"%h))
            R.do("call %s Fire2.Action_AddFuel"%h,"set %s Fire2.Fuel 60"%h,"wait .3"); s=dens(R,"outB",x,z,r,["call %s Fire2.Action_LightFire"%h],30); ev.append(("outB",p,x,z,r,s,"")); brk("outC",p,x,z,r)
            put(R,"noose",WANT["noose"]); x,z,r=stand("noose"); q=near("trapTrigger",x,z,r); print("   noose",q[:1]); R.do(*["call %s trapTrigger.SprungTrap"%i[0] for i in q[:1]],"wait 11"); b_=near("BuildingHealth",x,z,r); brk("noose",b_[0][1] if b_ else (x,0,z),x,z,r)
            put(R,"load","Fire"); h,p,x,z,r=lit("load"); R.do("capture t1630a","waitidle 30","wait 1"); brk("loadA",p,x,z,r); s=dens(R,"loadB",x,z,r,["restore t1630a","waitidle 40"],30); ev.append(("loadB",p,x,z,r,s,"")); print("   run after the load:",G.get(P,S.M+"._timer.Status"))
        R.finish()
        def rep(tag):
            for a,p,x,z,r,s,_ in ev:
                t0=s[0][0]-.05; q=play(R,t0-.5,x,z,r,40,.0,tag+a,False); q+=play(R,t0+2.2,x,z,r,5,.5,tag+"L"+a,False); w=6 if a=="noose" else 1.3
                print("==",tag,a,"t %.2f"%t0); print("   run   ",line(s,p,t0,w)); print("   replay",line(q,p,t0,w))
                if a=="f1": print("   the other: run",line(s,other,t0,1.1),"\n              replay",line(q,other,t0,1.1))
                d=[(round(c-t0,2),)+twice(l) for c,l in q if twice(l)[0]]; print("   twice:",d[:1],"..",d[-1:],len(d)); print("   without mesh:",sum(t.sort=="mesh" and t.root=="ForestOverlay_Part" and not t.mesh for c,l in q for t in l), "pieces at most run/replay",max(sum(t.sort=="mesh" and "|" not in t.root for t in at_(l,p,6)) for c,l in s),max(twice(l)[2] for c,l in q))
                b=play(R,t0-1,x,z,r,1,.3,tag+"B"+a,False); print("   back to before:",fl(at_(b[0][1],p,w)))
        rep("rep"); logs()
        if SET=="b":
            T.stop(); R.do("restore t1630pre","waitidle 40","wait 3"); watch(R); ev[:]=ev[:2]; print("the watcher's own pre and skull still stand"); rep("own")
        T.stop(); logs(); print(S.f)

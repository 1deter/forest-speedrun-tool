# step 1, and the run of steps 2 and 3: one molotov on bare ground, near
t0=time.time(); sid="e2e-t2283-l"; y=x.calm(r); seen={}
def what(n):
    def go(r,out):
        q=S.number(g.run(S.elapsed(r))[0]); seen[n]=(q,[ps(h,"main.simulationSpeed","main.startLifetime.constantMax","main.startLifetime.constantMin","main.duration","main.loop") for h in fires()[:5]])
    return go
mk=r.mark()
out=S.film(r,sid,[(0.6,lit((F.X+2,F.Z-2),300,30),"lit"),(0,("press Fire1","wait 1.0"),"g0"),(0,(),"g1"),(0,(),"g2"),(0,(),"g3"),(0,what("a"),None),(0,("wait 2.6",),"r5"),(0,("wait 0.6",),"r6"),(0,("wait 0.3",),"r7"),(0,("wait 1.2",),"r8"),(0,("wait 2",),"out")],state={"hands":True})
show("file",flames(sid)); show("moments",{k:round(v["t"],2) for k,v in out["at"].items()},"lit",out.get("lit")); show("read [count,time,paused,speed,life max,life min,duration,loop]",seen); show("errs",errs(mk)[:5],[l[22:] for l in r.said(mk).splitlines() if "no hook told of" in l]); show(round(time.time()-t0))

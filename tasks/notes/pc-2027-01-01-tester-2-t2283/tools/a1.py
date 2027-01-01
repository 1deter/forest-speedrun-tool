# step 1 and the run of step 2: one molotov on bare ground; its flame's own numbers read while it burns
t0=time.time(); sid="e2e-t2283-a"; y=x.calm(r); seen={}
def what(n):
    def go(r,out):
        f=fires(); seen[n]=[ps(h,"main.simulationSpeed","main.startLifetime.constantMax","main.startLifetime.mode","main.duration","main.loop") for h in f[:4]]
    return go
mk=r.mark()
out=S.film(r,sid,[(0.6,lit((F.X+2,F.Z-2),300,14),"lit"),(0,("press Fire1","wait 1.15"),"g0"),(0,what("a"),None),(0,("wait 0.5",),"g1"),(0,("wait 0.8",),"g2"),(0,what("b"),None),(0,("wait 0.8",),"g3"),(0,("wait 1",),"g4"),(0,("wait 4",),"g5")],state={"hands":True})
show("moments",{k:round(v["t"],2) for k,v in out["at"].items()},"lit",out.get("lit")); show("read",seen); show("file",flames(sid)); show("errs",errs(mk)[:5],[l[22:] for l in r.said(mk).splitlines() if "no hook told of" in l]); show(round(time.time()-t0),r.folder)

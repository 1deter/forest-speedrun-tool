x.leave(r); g.run("release all"); fresh(); x.calm(r); out_={}
def pos(): return min(closed(),key=lambda z:e2e.dist(z[1],YB))
def far5(r,out): look_at(YB,5,20); g.run("wait 1.5"); show("at 5 m",pos(),d.here(r))
def near(r,out):
    h,p=pos(); g.run("tp %.2f %.2f %.2f 270"%(p[0]+2.3,d.here(r)[1]-0.3,p[2]),*s.tilt(45)); g.run("wait 1.0"); show("at 2.3 m",pos(),d.here(r))
def op(r,out):
    h,p=pos(); root=parts(h)[1][0]; g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5"); show("opened",p,parts(root)[0],vals("get %s Transform.position"%root))
def one(r,out): g.run("press Take","wait 1.0")
def rest(r,out):
    for i in range(3): g.run("press Take","wait 0.6")
def crate(r,out): g.run("tp 749.4 78.6 614.6 270","wait 1.2",*s.tilt(20)); g.run("wait 2.0"); show("at the flare cases",d.here(r),zz())
m=r.mark()
out=s.film(r,"e2e-tan-case2",[(1.5,far5,"c5m"),(0,near,"cshut"),(0,op,"copen"),(0,one,"cone"),(0,rest,"call"),(0,crate,"cflare"),(0,("wait 1",),"end")])
show({k:v["t"] for k,v in out["at"].items()}); show([l for l in r.said(m).splitlines() if "recorded" in l and ("part" in l or "world" in l or "piece" in l)][:8]); show(errs(m))

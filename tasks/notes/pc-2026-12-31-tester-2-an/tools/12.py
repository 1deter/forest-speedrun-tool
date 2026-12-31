g.run("release all"); fresh(); x.calm(r); Y3=(1052.84,49.21,521.88)
def pos(): return min(closed(),key=lambda z:e2e.dist(z[1],Y3))
def near(r,out):
    g.run("tp %.2f %.2f %.2f 270"%(BZ[0]+3,53,BZ[2]),"wait 3"); a=pos(); look_at(Y3,1.6,45); show("before / after he comes",a,pos(),d.here(r))
def op(r,out):
    h,p=pos(); root=parts(h)[1][0]; keep(lr=root); g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5"); show("opened",p,parts(root)[0])
def one(r,out): g.run("press Take","wait 1.0"); show("moved since",vals("get %s Transform.position"%keep()["lr"]))
def rest(r,out):
    for i in range(3): g.run("press Take","wait 0.6")
def crate(r,out): g.run("tp 749.4 78.6 614.6 270","wait 1.2",*s.tilt(20)); g.run("wait 2.0"); show("at the flare cases",d.here(r),zz())
m=r.mark()
out=s.film(r,"e2e-tan-case3",[(1.5,near,"dshut"),(0,op,"dopen"),(0,one,"done"),(0,rest,"dall"),(0,crate,"dflare"),(0,("wait 1",),"end")])
show({k:v["t"] for k,v in out["at"].items()}); show([l for l in r.said(m).splitlines() if "Replay world: the run recorded" in l]); show(errs(m)); fresh(); x.calm(r); show(zz())

Y3=(1052.84,49.21,521.88)
def pos(): return min(closed(),key=lambda z:e2e.dist(z[1],Y3))
def near(r,out):
    g.run("tp %.2f %.2f %.2f 270"%(Y3[0]+7,53,Y3[2]),"wait 3"); a=pos(); q=d.here(r); g.run("axis Vertical 0.6 1.1","wait 1.3","release all",*s.tilt(40)); show("before / after he walks up",a,pos(),q,d.here(r))
    gap=d.here(r)[0]-Y3[0]
    if gap>2.3: g.run("axis Vertical 0.6 %.2f"%((gap-1.9)/4),"wait 1","release all",*s.tilt(45)); show("closer",pos(),d.here(r))
def op(r,out):
    h,p=pos(); root=parts(h)[1][0]; keep(lr=root); g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5"); show("opened",p,parts(root)[0])
def one(r,out): g.run("press Take","wait 1.0")
def rest(r,out):
    for i in range(3): g.run("press Take","wait 0.6")
def crate(r,out): g.run("tp 749.4 78.6 614.6 270","wait 1.2",*s.tilt(20)); g.run("wait 2.0"); show("at the flare cases",d.here(r),zz())
x.leave(r); m=r.mark()
out=s.film(r,"e2e-tan-case4",[(1.5,near,"fshut"),(0,op,"fopen"),(0,one,"fone"),(0,rest,"fall"),(0,crate,"fflare"),(0,("wait 1",),"end")])
show({k:v["t"] for k,v in out["at"].items()}); show([l for l in r.said(m).splitlines() if "Replay world: the run recorded" in l]); show(errs(m)); fresh(); x.calm(r); show(zz())

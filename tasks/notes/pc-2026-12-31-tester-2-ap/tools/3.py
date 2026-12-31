fresh(); x.calm(r)
def pos(): return min(closed(),key=lambda z:e2e.dist(z[1],keep().get("pp",SP)))
def near(r,out):
    g.run("tp %.2f %.2f %.2f 270"%(SP[0]+7,53,SP[2]),"wait 3"); a=min(closed(),key=lambda z:e2e.dist(z[1],SP)); look_at(SP,1.6,45)
    c=min(closed(),key=lambda z:0 if z[0]==a[0] else 9); show("before / after he comes",a,c,"pushed %.2f"%e2e.dist(a[1],c[1]),d.here(r)); keep(pp=c[1],pu=a[1])
def op(r,out):
    h,p=pos(); root=parts(h)[1][0]; keep(lr=root); g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5"); show("opened",p,parts(root)[0],solid(root))
def one(r,out): g.run("press Take","wait 1.0")
def rest(r,out):
    for i in range(3): g.run("press Take","wait 0.6")
def crate(r,out): g.run("tp 749.4 78.6 614.6 270","wait 1.2",*s.tilt(20)); g.run("wait 2.0"); show("at the flare cases",d.here(r),zz())
m=r.mark()
out=s.film(r,"e2e-tap-b",[(1.5,near,"shut"),(0,op,"open"),(0,one,"one"),(0,rest,"all"),(0,crate,"flare"),(0,("wait 1",),"end")])
show({k:round(v["t"],2) for k,v in out["at"].items()},out["said"]); show(errs(m)); fresh(); x.calm(r); show(zz())

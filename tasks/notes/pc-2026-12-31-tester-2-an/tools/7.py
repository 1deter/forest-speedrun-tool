g.run("release all"); m0=r.mark(); fresh(); show(keep().get("b"),errs(m0)); x.calm(r)
def far5(r,out): look_at((YB[0],YB[1],YB[2]),5,20); g.run("wait 1.5"); keep(live5=zz())
def near(r,out): look_at(YB,1.8,45)
def op(r,out):
    h,p=min(closed(),key=lambda z:e2e.dist(z[1],YB)); root=parts(h)[1][0]; keep(root=root); g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5"); show("opened",h,p,parts(root)); show(stuff(YB))
def take(r,out): g.run("press Take","wait 1.0"); show("after one Take",stuff(YB))
def rest(r,out):
    for i in range(3): g.run("press Take","wait 0.6")
    show("after four",stuff(YB))
def crate(r,out): g.run("tp 763.5 79.5 622.8 270","wait 1.2",*s.tilt(20)); g.run("wait 2.5"); show("at the flare cases",d.here(r),zz())
if x.files(r).in_list(r,"e2e-tan-case"): show("spot is there")
m=r.mark()
out=s.film(r,"e2e-tan-case",[(1.5,far5,"case-5m"),(0,near,"shut"),(0,op,"open"),(0,take,"one"),(0,rest,"all"),(0,crate,"flare"),(0,("wait 1",),"end")])
show({k:v["t"] for k,v in out["at"].items()},"live 5 m",keep()["live5"]); show(out["said"]); show(errs(m))

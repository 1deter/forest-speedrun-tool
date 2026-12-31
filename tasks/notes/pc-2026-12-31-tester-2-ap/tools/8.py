fresh()
x.calm(r)
def pos(h=None): return min(closed(),key=lambda z:e2e.dist(z[1],keep().get("pp",SP)))
def shove(r,out):
    g.run("tp %.2f %.2f %.2f 270"%(SP[0]+6,53,SP[2]),"wait 3"); keep(pp=SP); h,p=pos(); root=parts(h)[1][0]
    q=g.run("set %s Rigidbody.velocity -10.6,2.2,0"%root,"wait 2.5",errors_ok=True); a=[z for z in closed() if z[0]==h][0]; show("shoved %.2f m"%e2e.dist(p,a[1]),p,a[1],q[0].error,solid(root)); keep(pu=p,pp=a[1],lr=root)
def near(r,out):
    p=keep()["pp"]; q=d.here(r); g.run("tp %.2f %.2f %.2f 270"%(p[0]+5.5,p[1]+2,p[2]),"wait 1.5"); q=d.here(r); g.run("axis Vertical 0.6 %.2f"%max(0.1,(q[0]-p[0]-2.0)/3.8),"wait 1.2","release all",*s.tilt(40)); show("he",d.here(r),"it",pos())
def op(r,out):
    h,p=pos(); root=parts(h)[1][0]; g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5"); show("opened %.2f m off"%e2e.dist(p,keep()["pu"]),p,parts(root)[0],solid(root)); keep(op=p)
def one(r,out): g.run("press Take","wait 1.0")
def crate(r,out): g.run("tp 749.4 78.6 614.6 270","wait 1.2",*s.tilt(20)); g.run("wait 1.5")
m=r.mark()
out=s.film(r,"e2e-tap-e",[(1.5,shove,"thrown"),(0,near,"shut"),(0,op,"open"),(0,one,"one"),(0,crate,"flare"),(0,("wait 1",),"end")])
show({k:round(v["t"],2) for k,v in out["at"].items()}); show(errs(m))

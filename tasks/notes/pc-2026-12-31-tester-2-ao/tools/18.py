fresh(); x.calm(r); m=r.mark()
def stand1(r,out):
    g.run("tp 981.5 64.5 -593.7 270","wait 2"); h,p,root=case4(); q=d.here(r); g.run("axis Vertical 0.6 %.2f"%max(0.1,(q[0]-p[0]-2.0)/4),"wait 1","release all",*s.tilt(35)); g.run("wait 0.3"); keep(p4r=root)
def op(r,out):
    h,p,root=case4(); g.run("call %s SuitCase.Open_Perform"%h,"wait 1.5"); show("opened",p,parts(root)[0],near_items())
def one(r,out): g.run("press Take","wait 1.0"); show("after one",near_items())
out=s.film(r,"e2e-tao-p",[(1.5,stand1,"shut"),(0,op,"open"),(0,one,"one"),(0,("wait 1",),"end")]); show({k:v["t"] for k,v in out["at"].items()}); fresh(); x.calm(r)
def stand2(r,out): g.run("tp 970 64.5 -606 330","wait 2.5",*s.tilt(20)); g.run("wait 0.4"); show("second at",d.here(r),zone(keep()["c"]))
out=s.film(r,"e2e-tao-q",[(1.5,stand2,"there"),(0,("wait 1.5",),"end")]); show({k:v["t"] for k,v in out["at"].items()}); show(errs(m)); fresh(); x.calm(r); show(zz(),d.here(r))

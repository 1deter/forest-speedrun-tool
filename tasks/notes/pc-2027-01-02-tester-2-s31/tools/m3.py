# step 2's fire once more, seen from above it: is the unlit stick under the flames in the replay (T-2611)?
Q=r.load("37_every_building") if 0 else None
b.clean(r); st={}
def fire2(r_,out):
    b.put(r,"Fire",636.0,-712.0,back=10,reach=10); h_=b.of(r,"Fire2",636.0,-712.0,within=10); a=h_[0][1]; st["a"]=a; out["lit"]=b.light(r,a[0],a[2]); g.run("wait 2")
    V_=[a[0],a[1]+.6,a[2]-2.2]; st["V"]=V_; look(V_,a,None,.6); S.moment(r,out,"down")
SF="e2e-s31-fire%s"%time.strftime("%M%S"); OFi=S.film(r,SF,[(1.5,fire2,None),(0,("wait 0.3",),"end")],state={"hands":True}); show("lit",OFi.get("lit"),st)
mk=S.show(r,SF); S.view(r,"FirstPerson"); g.run(*S.stand(r,OFi["at"]["down"]["t"])); g.run("wait 0.5"); r.shot("re-down"); x.leave(r); show(errs(mk)); b.clean(r); crop(["run-down","re-down"],"m3",(.25,.2,.75,1))

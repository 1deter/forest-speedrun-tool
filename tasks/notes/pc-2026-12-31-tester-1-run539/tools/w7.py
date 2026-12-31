MID=lambda: (sum(p[0] for p in HOME.values())/3,min(p[1] for p in HOME.values()),sum(p[2] for p in HOME.values())/3)
def inrun(r,o): g.run(*s.tilt(30)); g.run("wait 0.4"); s.moment(r,o,"stand"); check("in the run"); pic("w-live")
def replay(tag):
    m=r.mark(); s.show(r,S); s.view(r,"FirstPerson"); t,e=o["at"]["stand"]["t"],o["at"]["end"]["t"]
    g.run(*s.stand(r,t)); pic(tag+"-eyes"); check(tag+", in the replay"); s.view(r,"Free")
    for n,at in(("stand",t),("end",e)): g.run(*s.stand(r,at)); over_(MID(),3,3,45); pic("%s-free-%s"%(tag,n))
    x.leave(r); check(tag+", after leaving"); look(tag+"-after"); show("LOG",tag,*["\n  "+l for l in seen(m)]); logs(m,tag)

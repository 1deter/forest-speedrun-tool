def tk(r,o):
    c=[k for k in alldrops()]; show("in the run",alldrops()); at=pos(c[0])
    g.run("tp %.2f %.2f %.2f 270"%(at[0]+1.6,at[1]+1.6,at[2]),"wait 0.2",*s.tilt(45)); g.run("wait 0.4"); s.moment(r,o,"before"); g.run("hold Take 0.4","wait 0.9"); s.moment(r,o,"taken"); show("clubs lying",alldrops(),have(96))
o4=s.film(r,S4,[(0.8,tk,None)],state={"hands":True}); show({k:v["t"] for k,v in o4["at"].items()}); tb,tt=o4["at"]["before"]["t"],o4["at"]["taken"]["t"]
show("clubs after the run",alldrops()); m=r.mark(); s.show(r,S4)
s.view(r,"FirstPerson")
for n,t in(("before",tb),("taken",tt)): g.run(*s.stand(r,t)); pic("s3b-eyes-"+n)
s.view(r,"Free")
for n,t in(("before",tb),("taken",tt),("back",tb)): g.run(*s.stand(r,t)); over_(CL,1.8,1.8,45); pic("s3b-free-"+n)
show("length",x.get(r,"_clock.End") if 0 else "", "T",x.get(r,"_clock.T")); x.leave(r); near_(CL); pic("s3b-after"); show("clubs after leaving",alldrops()); show("LOG",*["\n  "+l for l in seen(m)])

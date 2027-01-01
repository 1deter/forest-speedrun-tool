def stand(zone,i,back,tilt):
    p=e2e.parse_vec(one_there(zone,i)[1]); g.run("tp %.2f %.2f %.2f 270"%(p[0]+back,p[1]+2.4,p[2]),"wait 1",*s.tilt(tilt))
a=R("before"); ok=False
for zone,i in (("Coins (1)",first1("Coins (1)",a)),("Coins",first1("Coins",a))):
    for back,tilt in ((1.3,62),(1.6,55)):
        stand(zone,i,back,tilt); m=r.mark(); g.run("capture t546-b3","wait 3","press Take","wait 0.6",timeout=120); ok=one_there(zone,i)[0]!="True"; show(zone,i,"pressed 3 s after the capture, taken:",ok)
        if ok: break
    if ok: break
g.run("wait 5"); show(cz(m),errs(m)); b1=R("5 s later"); far(5); go(); cmp(b1,R("400 m away and back"),"step 3, 3 s"); show("still gone:",b1[zone][i]=="0")

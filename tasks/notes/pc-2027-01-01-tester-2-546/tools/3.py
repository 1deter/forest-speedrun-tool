def stand(zone,i):
    p=e2e.parse_vec(one_there(zone,i)[1]); g.run("tp %.2f %.2f %.2f 270"%(p[0]+1.3,p[1]+2.4,p[2]),"wait 1",*s.tilt(62)); return p
a=R("before"); z=[i for i,c in enumerate(a["Meds"]) if c=="1"]
for w,i in ((1,z[0]),(3,z[1] if len(z)>1 else z[0])):
    stand("Meds",i); m=r.mark(); q=g.run("capture t546-b%d"%w,"wait %g"%w,"press Take","wait 0.6",timeout=120,errors_ok=True); show("taken",w,"s after a capture; still there:",one_there("Meds",i)[0][:30],[c.error for c in q if c.error]); g.run("wait 5"); show(cz(m),times(m),errs(m)); a2=R("5 s later")
b1=a2; far(5); show("far",d.here(r)); go(); cmp(b1,R("400 m away and back"),"step 3"); r.shot("3-back")

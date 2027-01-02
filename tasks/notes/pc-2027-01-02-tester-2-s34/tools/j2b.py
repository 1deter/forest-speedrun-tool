MK6=r.mark(); xx,yy,zz=LAND; Q="e2e-s34-quick%s"%time.strftime("%M%S")
g.run("tp %.1f %.1f %.1f 90"%(xx,yy,zz),"wait 1"); show(ln("capture "+Q,"wait 1.5",t=120)); g.run("tp %.1f %.1f %.1f 90"%(xx+12,yy,zz+5),"wait 1"); show("away",me())
show(ln("restore "+Q,"wait 2.5",t=200)); show("Quick load at",me()); r.shot("j-quick"); walk("walks")
show([l[21:170] for l in r.said(MK6).splitlines() if "in place: done" in l],errs(MK6)); cr("jq","j-quick",(0,0,1920,1080),700)

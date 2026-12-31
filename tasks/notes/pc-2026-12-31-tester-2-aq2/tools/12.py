def full(h): c=zcases(h)[0]; return (zmarks(h),c,solid(c[0]),[z for z in inside(c[0]) if not z.startswith("  ")])
fresh(); x.calm(r); by_z(); h=zh(); keep(zh=h); c=min(closed(20),key=lambda z:e2e.dist(z[1],ZC)); g.run("call %s SuitCase.Open_Perform"%c[0],"wait 1.2")
for i in range(4):
    g.run("axis Vertical 0.5 0.35","wait 0.5","release all",*s.tilt(48+4*i)); g.run("wait 0.3","hold Take 0.8","wait 1.3"); f=full(h); show("try",i,d.here(r),f[3]); r.shot("12-try%d"%i)
    if "inactive" in str(f[3]) or not any("Pants" in z for z in f[3]): break
g.run("tp %.2f %.2f %.2f 270"%(ZC[0]+5,ZC[1]+2.2,ZC[2]),"wait 2",*s.tilt(25)); g.run("wait 0.5"); a=full(h); r.shot("12-before"); show("he",d.here(r),a)
m=watch(); at("open","12-replay-open"); show("in it",zmarks(h)); at("flare","12-replay-flare"); g.run(TOG,"wait 4"); show("in it",st()["T"],zmarks(h)); end(); g.run("wait 5"); z=full(h); r.shot("12-after"); show("5 s after ESC",d.here(r),"ALIKE" if z==a else ("DIFFERS",z)); show(rel(m,"plant zone")[:2],errs(m))

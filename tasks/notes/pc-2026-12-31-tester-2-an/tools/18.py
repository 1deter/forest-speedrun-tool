m=r.mark(); show("before ESC",zz()); x.leave(r); time.sleep(8); k=keep()
show("10 s after ESC",zz(),"MpSync",vals(*["get %s GreebleZone.MpSync"%k[n] for n in ("case","flare","b")]),d.here(r),errs(m))
g.run("tp %.2f %.2f %.2f 270"%(1052.84+7,53,521.88),"wait 3","axis Vertical 0.6 1.0","wait 1.3","release all",*s.tilt(35)); g.run("wait 0.5"); c,o=inst(k["b"])
show("the watcher there",d.here(r),zz(),[a[:2] for a in o]); 
for a in o: show("  ",a[0],a[2],parts(a[0].split()[0])[0])
r.shot("18-watcher-there"); show(errs(m)); x.calm(r); r.unwind()

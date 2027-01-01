# ESC out of it at the camp, take and capture within 3 s: it stays gone
go(); R("as found"); a=R("x"); zone="Coins (1)"; i=int(3); p=e2e.parse_vec(one_there(zone,i)[1]); g.run("tp %.2f %.2f %.2f 270"%(p[0]+1.3,p[1]+2.4,p[2]),"wait 1",*s.tilt(62))
x.watch(r,"e2e-t546-n"); g.run("wait 2"); end(); t=time.time(); m=r.mark(); ok=take(zone,i); t1=time.time()-t; g.run("capture t546-e","wait 5",timeout=120); show("taken",ok,"%.1f s after ESC, capture right after"%t1); b1=R("5 s later"); show("  =>","PASS" if ok and b1[zone][i]=="0" else "FAIL","stays gone; others as before:",b1); show(cz(m),errs(m))

# step 8 with an empty list, as after a start without network
mk=r.mark(); r.site.down=True; CM=g.mod("community"); g.run("call %s %s.WebSpots.Clear"%(e2e.PLUGIN,CM),"call %s %s.WebInvalidate"%(e2e.PLUGIN,CM),"wait 0.3",errors_ok=True)
L.open_line(r); L.put(r,"downloadspot "); g.run("wait 3"); show("down",L.state(r),L.rows(r)[:6]); r.shot("k2"); L.close(r); r.site.down=False
# T-2197 step 7: two spots of one name; step 8: a key bound to deletespot; step 10: a copy of a full run
show("dup",L.do(r,"duplicatespot "+w17.MINE)); show("ren",L.do(r,"savespot Twin")); show("2nd",L.do(r,"savespot Twin")); L.open_line(r); L.put(r,"deletespot Twin"); show("twins",L.state(r)["hint"],L.rows(r)[:6]); r.shot("k3"); L.close(r)
show("bind",L.do(r,"bind f1 deletespot "+w17.MINE)); m2=r.mark(); K("3b",1); show([l[22:200] for l in r.said(m2).splitlines() if "ommand" in l][-2:],xf.in_list(r,w17.MINE)); show(L.do(r,"unbind f1")); show("errs",errs(mk))

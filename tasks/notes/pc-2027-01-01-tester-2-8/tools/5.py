r.step="3"; A=(625.0,-702.0)
for k,wt in ((6,1.702),):
    sid,o=fire(k,wt); show(sid,"lit called at",o.get("t0"),"wk",pair(sid)); mk=S.show(r,sid); S.view(r,"FirstPerson"); t0=o["t0"]; look(A,sid,(("u1",o["lists"]["u1"]["t"]),("before",t0-0.1),("lit",o["lists"]["lit"]["t"]))); S.over(r,mk)

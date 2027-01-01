# T-2858 2: three runs, each lit at another moment; watched, and the two times read
r.step="1"; CS=e2e.parse_value(g.run("get static:UnityEngine.Time time")[0].lines[0]); show("log so far",errs(0) if False else "")
for k,wt in ((1,0.3),(2,0.513),(3,0.777)):
    sid,o=fire(k,wt); A=(625.0,-702.0); show(sid,"lit called at",o.get("t0"),"wk",pair(sid))
    mk=S.show(r,sid); S.view(r,"FirstPerson"); t0=o["t0"]; look(A,sid,(("u1",o["lists"]["u1"]["t"]),("before",t0-0.1),("lit",o["lists"]["lit"]["t"])),("u1","lit")); S.over(r,mk)

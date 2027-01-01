# T-2858 6: it burns since before the run
r.step="7"; A=(625.0,-702.0); sid="e2e-58-old"; BB.clean(r)
def ready(r): BB.must(r,"Fire",*A); BB.light(r,*A); g.run("wait 1.5"); return M.to_start(r)
S.film(r,sid,[(1.5,lambda r,o:g.run(*BB.look_at(A[0],A[1]-2.1,back=2.2),*S.tilt(35),"wait 0.5"),None),(0,see("u1",A,sid),None),(0,("wait 2",),None),(0,see("u2",A,sid),None)],state={"hands":True,"prepare":ready})
o=S.known(r,sid); show("wk",pair(sid)); mk=S.show(r,sid); S.view(r,"FirstPerson"); look(A,sid,(("start",0.05),("u1",o["lists"]["u1"]["t"]),("u2",o["lists"]["u2"]["t"])),("u1",)); S.over(r,mk)

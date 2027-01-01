# step 3: pot, two things, WATCH about 10 s after the last, about 20 s, ESC
BB.clean(r); litfire(); put_pot(); ingredient(); g.run("wait 2"); ingredient(True); a=clock_(); t0=a[0][0]; show("last thing",a); g.run("wait 8.5"); b0=clock_(); mk=S.show(r,SPOT); tog(); g.run("wait 17"); n0=now_(); x.leave(r)
c=clock_(); show("before WATCH",b0,"after ESC",c,"own time gone round the replay",round(c[0][0]-b0[0][0],1)); d,e=done_by(t0); show("done",d,"s after the last thing, less the replay:",round(d-(c[0][0]-b0[0][0]),1) if d else None,e,"lying",lying()); show(said_(mk))

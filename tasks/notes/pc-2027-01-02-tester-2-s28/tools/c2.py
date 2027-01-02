# step 5: a start state within reach of the chair, looking at it; then 8 in the chair: E several times with the RESTART
at=B_()[1]; come(); p0=me(); g.run("capture e2e-s28-near",timeout=240); g.run("wait 0.6")
T_(); st_("5: seated"); mk=r.mark(); g.run("restore e2e-s28-near","wait 1.2",timeout=240); st_("5: Quick load to beside it"); T_(); st_("5: E without stepping away"); r.shot("c5"); T_(); st_("5: E"); walk()
clock.make_state(r,"e2e-s28-nr",(at[0],LAND[1],at[2]+2.2),hands=True,start="manual"); g.run("restart e2e-s28-nr","wait 1.2",timeout=240); g.run("yaw 180","wait 0.2",errors_ok=True); st_("5: start state beside the chair"); show(tells(mk))
come(); T_(); st_("5: seated"); mk=r.mark(); g.run("restart e2e-s28-nr","wait 1.2",timeout=240); st_("5: RESTART"); r.shot("c6"); T_(); st_("5: E without stepping away"); T_(); st_("5: E"); show(tells(mk)); walk()
for n in range(3):
    come(); T_(); st_("8: seated"); mk=r.mark(); g.run("restart e2e-s28-chr",*["press Take"]*(3+3*n),"wait 1.5",timeout=240,errors_ok=True); st_("8: RESTART with E %d times"%(3+3*n)); walk(); show(errs(mk)[:3],tells(mk))
small("c5"); small("c6")

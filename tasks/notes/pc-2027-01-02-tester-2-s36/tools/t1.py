# T-2895 step 1, first half
P0=setup("x"); read("1 placed"); U1="e2e-s36-wall%s"%time.strftime("%M%S"); x.clock(r).make_state(r,U1,P0,narrow=True,hands=True); read("1 captured"); g.run(*S.tilt(5)); r.shot("t1-a")
for i in (1,2,3): rs(U1); read("1 RESTART %d"%i)
g.run(P_("Stand",660,-716.5,0),"wait 0.6",*S.tilt(5)); r.shot("t1-b"); o={}; fin(r,o); show(o); read("1 finished"); r.shot("t1-c"); rs(U1); read("1 RESTART after the finish"); g.run(P_("Stand",660,-716.5,0),"wait 0.6",*S.tilt(5)); r.shot("t1-d")
grid("t1",["t1-a","t1-b","t1-c","t1-d"])

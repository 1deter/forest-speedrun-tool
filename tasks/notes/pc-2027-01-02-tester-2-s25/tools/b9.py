# T-2888 3's last part: dried after a RESTART, eaten, RESTART: back and raw
R33.again(r,SR); fast(10); z=time.time()
while time.time()-z<62:
    g.run("wait 1.5"); f_=R33.foods(r,FB); en=[tuple(round(c) for c in v[1]) for v in S.nearest(r,"EnemyHealth",60)][:3]
    if not f_ or f_[0][1]!="Cooking": break
fast(1); show("dried",f_,"enemies",en,"rack",len(BB.of(r,"DryingRack",*FB))); q=S.nearest(r,"EatCooked",25); show("to eat",q[:3]); g.run("set player PlayerStats.Fullness 0.4"); at=BB.of(r,"Cook",*FB)[0][1]
q=[v for v in q if math.dist(v[1],at)<1.5] or q; g.run("tp %.2f %.2f %.2f 270"%(at[0]+1.9,at[1]-.6,at[2]),*S.tilt(5),"wait 1"); a=ful(); e_=g.run("call %s EatCooked.GrabEnter"%q[0][0],"wait 0.3","hold Take 1.2","wait 2.5",errors_ok=True); show([v.error for v in e_ if v.error],"fullness",a,ful(),"left",R33.foods(r,FB)); r.shot("eaten"); small("eaten")
R33.again(r,SR); rs("RESTART after eating"); show(errs(mk)[:3])

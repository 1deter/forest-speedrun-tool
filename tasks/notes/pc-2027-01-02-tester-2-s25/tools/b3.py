# what takes the rack away while the clock runs fast
mk=r.mark(); R33.again(r,SR); show("cheats",[S.value(v) for v in g.run("get static:Cheats NoEnemies","get static:Cheats GodMode")]); fast(10); o=[]; z=time.time()
while time.time()-z<50:
    f_=R33.foods(r,FB); e_=S.nearest(r,"EnemyHealth",80); a_=S.nearest(r,"animalHealth",12); o.append((round(time.time()-z,1),f_,len(BB.of(r,"DryingRack",*FB)),"enemies",[tuple(round(c) for c in q[1]) for q in e_][:3],"animals",len(a_)))
    if not f_ or f_[0][1]!="Cooking": break
    g.run("wait 5")
fast(1); show(*o[-4:],sep="\n") if 0 else [show(v) for v in o[-4:]]; r.shot("gone"); small("gone"); show([l[:170] for l in r.said(mk).splitlines() if "Bridge" not in l][-25:])

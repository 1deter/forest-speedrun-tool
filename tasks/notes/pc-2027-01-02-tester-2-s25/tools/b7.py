# where the piece made anew goes while it dries: its age, the rack, who is near, each 1.5 s at ten times
def watch_(tag,sec=62):
    mk=r.mark(); fast(10); z=time.time(); o=[]
    while time.time()-z<sec:
        f_=R33.foods(r,FB); o.append((round(time.time()-z,1),f_[:2],"rack",len(BB.of(r,"DryingRack",*FB)),"enemies",[tuple(round(c) for c in q[1]) for q in S.nearest(r,"EnemyHealth",60)][:3],"animals",len(S.nearest(r,"animalHealth",10))))
        if not f_ or f_[0][1]!="Cooking": break
        g.run("wait 1.2")
    fast(1); show(tag,len(o)); [show(v) for v in o[:1]+o[-3:]]; show([l[:190] for l in r.said(mk).splitlines() if "Bridge" not in l and not re.search("Perf|Frame \(|cameras|  ",l[:60])][-8:])
R33.again(r,SR); rs("raw, kept or anew"); watch_("first"); rs("end")

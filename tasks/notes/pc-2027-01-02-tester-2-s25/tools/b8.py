# T-2888 3: the piece that dried after a RESTART taken and eaten; RESTART; then an ordinary spot: RESTART, Quick load
rs("dried after a RESTART"); g.run("set player PlayerStats.Fullness 0.4"); ful=lambda:[S.value(v) for v in g.run("get player PlayerStats.Fullness","get player PlayerStats.Health")]; at=BB.of(r,"Cook",*FB)[0][1] if BB.of(r,"Cook",*FB) else None
for d,pit in ((1.6,10),(1.2,20),(2.0,0)):
    if not R33.foods(r,FB): break
    g.run("tp %.2f %.2f %.2f 270"%(at[0]+d,at[1]-.6,at[2]),*S.tilt(pit),"wait 1"); r.shot("eat-b"); a=ful(); g.run("press Take","wait 2"); show(d,a,ful(),"left",R33.foods(r,FB))
r.shot("eat-a"); R33.again(r,SR); rs("RESTART after"); mk=r.mark()
g.run("restart e2e-s25-land","wait 0.5",timeout=300); fr_("ordinary RESTART"); walk(); g.run("capture e2e-s25-plain",timeout=240); g.run("wait 0.5"); c=me(); g.run("tp 660 95.3 -680 90","wait 1","restore e2e-s25-plain","wait 0.5",timeout=240); show("captured at",c); fr_("ordinary Quick load"); walk(); show(errs(mk))
sheet("eat",["eat-b","eat-a"],2,".png"); i=Image.open(r.folder/"eat.jpg"); i.resize((1000,int(i.height*1000/i.width))).save("C:/ForestCopies/s25-eat.jpg",quality=85)

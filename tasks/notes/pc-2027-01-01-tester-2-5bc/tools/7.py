r.step="5a-5"; BB.clean(r); p=up("LogCabin",618,-720); 
if p:
    g.run(*BB.look_at(*p,back=16)); show("health",BB.of(r,"BuildingHealth",*p,14),BB.of(r,"BuildingHealthChunk",*p,14)[:4],BB.of(r,"FoundationHealth",*p,14)); show(r.folder/(r.shot("cabin-up")+".png"))
BB.clean(r); q=up("WallDefensiveGate",*A_,half=4)
if q:
    h=BB.of(r,"WallDefensiveGate",*q,9); show("gate",h); 
    for l in h: show(g.run("get %s WallDefensiveGate._target1"%l[0],"get %s WallDefensiveGate._target2"%l[0],errors_ok=True)[0].lines, g.run("get %s WallDefensiveGate._target2"%l[0],errors_ok=True)[0].lines)
    g.run(*BB.look_at(*q,back=7)); show(r.folder/(r.shot("gate2-up")+".png"))

# T-2329 6 again at the cannibals of the camp spot, who do attack
c5=r.shared("05_clock_start"); f=c5.first(r); SID="e2e-7-camp"; EL="get "+f.path(g,"_timer.Run.Recorder.Elapsed")
r.cheats(GodMode=True,NoEnemies=False); g.run("tab close","restart "+SID,timeout=200); r.until("wait",lambda: f.holding(g),12); g.run("wait 0.5"); k=r.mark(); f.move(g); o=[]; end=time.time()+35
g.run("set static:Cheats GodMode false")
while time.time()<end:
    b_=g.run("set player PlayerStats.HealthTarget 100","set player PlayerStats.Health 100","get player PlayerStats.Armor",*([EL,c5.HEALTH]*50),errors_ok=True,timeout=60); v=b_[-100:]
    o+=[(S.number(v[i]),S.number(v[i+1])) for i in range(0,100,2)]; arm=b_[2].lines
g.run("set static:Cheats GodMode true"); o=[q for q in o if None not in q]
d=[(round(b_[0],3),round(b_[1]-a[1],1)) for a,b_ in zip(o,o[1:]) if b_[1]-a[1]<-.5]
show("armour",arm,"reads",len(o),"gap",round((o[49][0]-o[0][0])/49,4),"falls",d[:70]); n=S.lib(r).files(r).runs(SID)
g.run("tp %.1f 97 %.1f"%(f.END,f.Z),"wait 1.5"); show("hit lines",sum("hit-by-enemy" in l for l in r.said(k).splitlines())); p=S.lib(r).files(r).runs(SID); show([str(q)[-60:] for q in p])
r.cheats(GodMode=True,NoEnemies=True)

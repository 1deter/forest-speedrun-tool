r.cheats(GodMode=True,NoEnemies=False); hd=set(roots())
hs=[male(5+i%3)[0] for i in range(8)]
for h in hs: g.run("set %s EnemyHealth.douseMult 2"%h,"set %s EnemyHealth.Health 4"%h,"call %s EnemyHealth.Burn"%h,errors_ok=True)
t=time.time()
while len(dumm(hd))<8 and time.time()-t<30: time.sleep(.5)
r.cheats(NoEnemies=True); d=dumm(hd); show("made",len(d),"%.1f s"%(time.time()-t))
for i,h in enumerate(d): g.run("set %s Transform.position %.2f,%.2f,%.2f"%(h,P1[0]-3-1.6*(i//3),93.0,P1[2]+(i%3-1)*2))
g.run("wait 1.5"); perf("n10a"); 

fresh(); x.calm(r); by_z(); c=min(closed(20),key=lambda z:e2e.dist(z[1],ZC)); g.run("call %s SuitCase.Open_Perform"%c[0],"wait 1.2"); g.run("tp %.2f %.2f %.2f 270"%(ZC[0]+5,ZC[1]+2.2,ZC[2]),"wait 2.5")
m=watch(); at("open","17-0")
for i in range(1,4): g.run("wait 0.3"); r.shot("17-%d"%i)
show(rel(m,"Replay start")[:1],[l for l in r.said(m).splitlines() if "uit" in l.lower()][:4]); end()

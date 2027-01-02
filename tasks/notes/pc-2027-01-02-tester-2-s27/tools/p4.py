def geese(f):
    for h_,_ in S.nearest(r,"gooseController",9000): g.run(*["set %s gooseController.%s %s"%(h_,a_,v_) for a_,v_ in f])
def undogeese(): geese((("debugGeese","false"),("debugFlyTime","20"),("debugStartFlyTime","25"),("debugOnWaterTime","20")))
g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true","tp 642 66 402.7 90","wait 2"); geese((("debugGeese","true"),("debugFlyTime","4"),("debugStartFlyTime","2"),("debugOnWaterTime","200")))
for i in range(12):
    q=S.nearest(r,"newGooseAi",3000); show(i*5,[(round(math.dist(a,(642,61,402.7))),round(a[1])) for _,a in q]); 
    if q and math.dist(q[0][1],(642,61,402.7))<60 and q[0][1][1]<64: break
    g.run("wait 5")
for h_,_ in S.nearest(r,"gooseController",9000): show([l.strip()[:70] for l in g.run("fields %s gooseController"%h_)[0].lines if re.search("OnWater|takeOff|initStart|replenish|Disabled|debug",l)])

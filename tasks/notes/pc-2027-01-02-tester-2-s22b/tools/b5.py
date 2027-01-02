# T-1258: away and back: do geese sit at the lake on a fresh arrival?
for h_ in [q[0] for q in S.nearest(r,"gooseController",5000)]: g.run(*["set %s gooseController.%s %s"%(h_,a_,v_) for a_,v_ in (("debugGeese","false"),("debugFlyTime","20"),("debugStartFlyTime","25"),("debugOnWaterTime","20"))])
g.run("tp 650 96 -693 0","wait 8","tp 642 62 402.7 90","wait 3")
for i in range(4): show([(round(v[0]),round(v[1][1])) for v in gees()[2]][:11]); g.run("wait 3")

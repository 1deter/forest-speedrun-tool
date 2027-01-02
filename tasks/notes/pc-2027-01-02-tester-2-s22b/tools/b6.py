# T-1258: the lake again on a fresh arrival
g.run("tp 642 62 402.7 90","wait 3")
for i in range(5): show([(round(v[0]),round(v[1][1])) for v in gees()[2]][:11],[S.value(v) for v in g.run(*["get %s gooseController.geeseOnWater"%q[0] for q in S.nearest(r,"gooseController",5000)])]); g.run("wait 5")

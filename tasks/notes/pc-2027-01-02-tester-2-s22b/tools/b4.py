# T-1258: call the geese back to this lake with the game's own debug times; how they come
g.run("tp 642 62 402.7 90","wait 0.5")
for h_ in [q[0] for q in S.nearest(r,"gooseController",5000)]:
    for f_,v_,o_ in (("debugGeese","true","false"),("debugFlyTime","4","20"),("debugStartFlyTime","2","25"),("debugOnWaterTime","90","20")): r.undo("set %s gooseController.%s %s"%(h_,f_,o_)); g.run("set %s gooseController.%s %s"%(h_,f_,v_))
z=time.time()
while time.time()-z<50:
    o=gees()[2]; show(round(time.time()-z),[(round(v[0]),round(v[1][1])) for v in o][:11]); g.run("wait 6")
    if len(nearg())>2: break

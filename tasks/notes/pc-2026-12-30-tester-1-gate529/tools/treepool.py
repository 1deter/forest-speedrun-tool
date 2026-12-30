exec(open("C:/ForestCopies/t104/c.py").read())
T="static:ForestOverlay.Game.TreeViews"
print(run("type WallDefensiveGateArchitect 5000 max=9")[0].lines, run("type WallChunkArchitect 5000 max=9")[0].lines)
run("tp 650 96 -693 270","wait 1"); print("within 120 m of the flat place:",run("type WallDefensiveGateArchitect 120 max=9")[0].lines); run("tp 428 78.4 -4 0","wait 1")
for gap in (0.5,8,0.5,8):
    m=mark(); s=run("set %s _noPool false"%T)[0]
    run("restore e2e-t104-y","wait %g"%gap,"restore e2e-t104-y load"); end=time.time()+60
    while not said(m,"finished: Mono") and time.time()<end: time.sleep(1)
    time.sleep(7)
    print("gap",gap,"set:",s.error or "ok","| pool now:",run("get %s _noPool"%T)[0].lines,[l[23:230] for l in said(m,"TreeViews","xception")],flush=True)
shot("after-trees")

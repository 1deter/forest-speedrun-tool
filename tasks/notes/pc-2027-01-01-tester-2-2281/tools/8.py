EK="static:ForestOverlay.Game.EnemyKeeper"; UT="static:UnityEngine.Time"
def stop(tag,sid,pre=()):
    g.run("release all",*pre,"select "+sid,timeout=60); g.run("restart "+sid,"wait 4",timeout=300)
    a=[S.number(z) for z in g.run("get %s timeScale"%UT,"get %s time"%UT,"get %s PlacedTime"%EK,"get static:ForestOverlay.Game.EnemyKeeper MembersPlaced",errors_ok=True)[:3]]
    show(tag,"scale",a[0],"stopped %.2f s of game time after the placement"%(a[1]-a[2]),"holding",f.holding(g)); return a

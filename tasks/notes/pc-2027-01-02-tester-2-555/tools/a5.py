# step 5 the watcher's own tweens, then step 3 at x1 once more
g.run("set static:Cheats GodMode false","set player PlayerStats.Fullness 0.1","set player PlayerStats.Thirst 0.9","set player PlayerStats.Health 15","wait 1")
def hd(n): return re.search(r"#-?\d+"," ".join(g.run("get static:TheForest.Utils.Scene HudGui."+n)[0].lines)).group(0)
OW=["get %s TweenAlpha.value"%hd(n) for n in ("StomachOutline","HealthBarOutline","ThirstOutline")]
wv=wave(OW,4); show("own",[period(wv,j) for j in range(3)])
g.run("set player PlayerStats.Fullness 1","set player PlayerStats.Thirst 0","set player PlayerStats.Health 100","set static:Cheats GodMode true")
mk=S.show(r,"t2286-blink"); g.run(*S.stand(r,low-1)); show("paused",x.get(r,"_clock.Paused"),"speed",x.get(r,"_clock.Speed")); g.run("call %s._clock.TogglePause"%RC,"wait 0.3")
wv=wave(LN4,4); show("x1 clock",x.get(r,"_clock.T"),"speed",x.get(r,"_clock.Speed"),"scale",g.get("static:UnityEngine.Time","timeScale"),[(BN[k],period(wv,j)) for j,k in enumerate(IDX)])
S.hold(r); x.leave(r); show("log",errs(mk),x.ending(r,mk)[-2:])

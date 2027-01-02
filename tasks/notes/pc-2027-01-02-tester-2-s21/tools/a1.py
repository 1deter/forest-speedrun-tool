# T-2286: a run whose low marks come on; first a part without them, then all five
LOW=("set static:Cheats GodMode false","set player PlayerStats.Fullness 0.1","set player PlayerStats.Thirst 0.9","set player PlayerStats.Health 15","set player PlayerStats.Energy 8","set player PlayerStats.Stamina 5")
r.undo("set player PlayerStats.Fullness 1","set player PlayerStats.Thirst 0","set player PlayerStats.Health 100","set player PlayerStats.Energy 100","set static:Cheats GodMode true")
o=S.film(r,"t2286-blink",[(3,None,"well"),(5,LOW+("wait 1.5",),"low"),(9,("set player PlayerStats.Health 15","wait 1.5"),"low2"),(14,("set player PlayerStats.Health 15",),"low3"),(18,None,"end")],state={"hands":True},more=("player PlayerStats.Fullness","player PlayerStats.Thirst","player PlayerStats.Health","player PlayerStats.Energy"))
show({k:(round(v["t"],2),v.get("more")) for k,v in o["at"].items()}, o.get("said"))
mk=S.show(r,"t2286-blink")
g.run(*S.stand(r,o["at"]["low2"]["t"])); r.shot("w0")
show([l[-900:] for l in r.said(mk).splitlines() if "Replay dial" in l], errs(mk))
b("children static:Scene HudGui","get %s._clock.Duration"%S.runner(r))

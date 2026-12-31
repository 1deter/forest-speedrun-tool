r.cheats(GodMode=True,NoEnemies=True); show("lying before",loose(30)); m4=r.mark()
restart("s4-restart1"); restart("s4-restart2"); restart("s4-restart3",p=False)
show("a Full load among them?",[l.split("] ",1)[-1][:150] for l in r.said(m4).splitlines() if re.search("scene 'ForestMain|after the load",l)])
TAG="-k"
for k in("Stick","Club","Rock"): take(k)
restart("s4-restart4")

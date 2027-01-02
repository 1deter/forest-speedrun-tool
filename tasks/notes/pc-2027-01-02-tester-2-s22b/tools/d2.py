# an animal beside him by the game's own command, lit: does it burn, how is it read
g.run("set static:Cheats GodMode true","tp 650 96 -693 0","wait 1"); R22=r.shared("22_game_commands"); show([n for n in dir(R22) if not n.startswith("_")][:40])
ent("spawnanimal deer"); g.run("wait 2"); shut(); a=S.nearest(r,"animalHealth",60); show(a,[l.strip()[:80] for l in g.run("type animalHealth 60",errors_ok=True)[0].lines])
h=a[0][0]; FR="get %s animalHealth.Fire.spawnParticleController.spawnedPrefab"%h; g.run("call %s animalHealth.Burn"%h,"wait 0.5")
for i in range(3): show([(v.error or v.lines[:1]) for v in g.run(FR,"get %s animalHealth.Health"%h,"get %s animalHealth.Fire.activeSelf"%h,"get %s Transform.position"%h,"wait 1",errors_ok=True)][:4])
at=S.nearest(r,"animalHealth",60)[0][1]; g.run(*S.before_it(at,4,15),"wait 0.3"); r.shot("deer"); small("deer",None,(int(W_*.2),int(H_*.25),int(W_*.8),int(H_*.85)),600)

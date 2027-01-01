g.run("set static:Cheats GodMode true","set static:Cheats NoEnemies false","tp 545 56 -13 270","wait 6",errors_ok=True,timeout=60)
show([(n,[round(c) for c in p]) for h,n,p in enemies(5000)]); show(quick(enemies(90))); pic("camp")

# a savestate made in a cave loaded at the camp, and the other way round
m0=r.mark(); g.run("release all","tp 1283.92 -70.59 612.88","wait 5"); show("in the cave",feet()); capt("t546-cave",3); g.run("tp %.2f %.2f %.2f 270"%BY,"wait 4"); R("out at the camp again (tp, the game's own doing)")
rest("t546-cave",4); show(feet()); rest("t546-a",5); show(feet()); cmp({'Coins':'01001001','Coins (1)':'00111011','Meds':'00111'},R("the camp's state loaded in the cave"),"step 7, loads"); show("errors",errs(m0))

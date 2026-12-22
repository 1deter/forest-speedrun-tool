import b
P="call static:RD306Bu "
b.run("\n".join(["uploads off","tp 640 97 -700 270","wait 1.5",P+"Put 640 -700 270",P+"Make Stairs","wait 0.8",P+"Points 632,97.5,-700/632,93.2,-692","wait 0.6",P+"Place","wait 1.2",P+"Build","wait 1.2"]),40)
b.show(b.run(P+"ListC\nset static:Cheats NoEnemies true\nset static:TheForest.Utils.LocalPlayer Stats.Fullness 1",20))

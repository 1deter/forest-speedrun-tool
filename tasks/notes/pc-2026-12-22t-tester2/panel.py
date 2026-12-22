import b,sys
P="call static:RD%s"%sys.argv[1]
b.show(b.run("\n".join(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","wait 1","set static:Cheats GodMode true","set static:TheForest.Utils.LocalPlayer Stats.Fullness 1","set static:TheForest.Utils.LocalPlayer Stats.Energy 100",
 "restart s-17a000000001","wait 1.5",P+"Pan Find 39.47 82.01 668.9",P+"Pan Desc",P+"Pan Lamp 37 84 671 1.5",P+"Tr Info","tp 37.2 82.6 671.2 142","wait 2","shot q0",P+"Tr Info","wait 1",P+"Pan Break",P+"Tr Info","wait 0.5","shot q1","wait 2.5",P+"Tr Info","tp 34.1 125 672.83 0","wait 1.5",P+"Tr Info"]),110))

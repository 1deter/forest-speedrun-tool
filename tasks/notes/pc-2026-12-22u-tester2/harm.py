"""harm.py <n>: T-1100, WATCH in the cave with god mode off: health in the replay and after it"""
import b,sys
n=sys.argv[1]; P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"; H=["call static:RD%sHf Hp"%n,"get static:Cheats GodMode","get %s._camOn"%P]
L=["set static:Cheats GodMode false","restart s-17a000000002","wait 0.5","echo before"]+H+["call static:RD%sRep Watch C:/ForestCopies/2/BepInEx/config/ForestOverlay/runs/s-17a000000002/20261222_061305_7.072.run s-17a000000002"%n,"wait 3"]
for i in range(4): L+=["echo replay %d"%i]+H+["wait 3"]
L+=["shot h5","call %s.ToggleReplayCamera"%P,"wait 0.4","echo ended"]+H+["wait 6","echo 6 s after"]+H
for c,r in b.run("\n".join(L),60):
    r=[x for x in r if not x.startswith("ok (") and "__done" not in x and "screenshot" not in x]
    if c.startswith("echo"): print(c[5:])
    elif c.startswith(("get","call")): print("    "+" ".join(r)[-60:])

"""gat.py <n>: T-1130, the game's lines in a replay and after each way out; god mode at each step"""
import b,sys
n=sys.argv[1]; P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
W="call static:RD%sRep Watch C:/ForestCopies/t18/runs/act2.run none"%n
Q=["get static:TheForest.Utils.Scene HudGui.Grid.transform.localPosition.x","get static:Cheats GodMode","get %s._camOn"%P]
L=["go s-7e572a000001","wait 1","echo before"]+Q+["shot g1",W,"wait 1.5","echo in"]+Q+["shot g2","call %s.ToggleReplayCamera"%P,"wait 0.6","echo ended"]+Q+["shot g3",W,"wait 1.2","echo in2"]+Q+["go s-7e572a000001","wait 0.8","echo go"]+Q+["shot g4",W,"wait 1.2","echo in3"]+Q+["restart s-7e572a000001","wait 1","echo restart"]+Q+["shot g5",W,"wait 1.2","echo in4"]+Q+["go s-16a000000001","wait 1","echo other spot"]+Q
o=""
for c,r in b.run("\n".join(L),60):
    r=[x for x in r if not x.startswith("ok (") and "__done" not in x and "screenshot" not in x]
    if c.startswith("echo"): print(o); o=c[5:]+":"
    elif c.startswith("get"): o+=" "+r[0].split("=")[-1].strip()
    elif any("rror" in x or "says" in x for x in r): o+=" ["+r[0][:90]+"]"
print(o)

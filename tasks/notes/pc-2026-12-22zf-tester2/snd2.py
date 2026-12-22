"""snd2.py: page turns, a real pickup, then ~40 s among woken cannibals; report"""
import b,os
O="../out/snd2.txt"
if os.path.exists(O): os.remove(O)
Q="call static:ForestOverlay.Game.SoundProbe "; A="call static:RD401 Append ForestOverlay.Game.SoundProbe Report C:/ForestCopies/t29/out/snd2.txt"; I="call static:TheForest.Utils.LocalPlayer Inventory."; P="call static:RD401"
L=[Q+"Begin","call #-58318 SelectPageNumber.OnClick","wait 0.8","call #-58534 SelectPageNumber.OnClick","wait 0.8",A,"press SurvivalBook 4","wait 1",
"tp 862.7 125.2 -889.6 180","wait 3","shot b1","press Take 4","wait 1.5",A,
"restart s-16a000000001","waitidle 20","wait 1",I+"Equip 80 false","tp 655 95.3 -688 0","wait 1",Q+"Begin",P+"Tr WakeAll 75"]
for i in range(18): L+=["wait 2","press Fire1 4"]+(["shot f%d"%(i//6)] if i%6==3 else [])
L+=[A,P+"Tr Info",Q+"End","tp 650 97 -620 180"]
for c,r in b.run("\n".join(L),90):
    t=" ".join(r)
    if "rror" in t or "Tr " in c: print(c[-60:],t[:250])
for t in open(O,encoding="utf-8").read().split("@@\n")[1:]: print("=====\n"+t[:4200])

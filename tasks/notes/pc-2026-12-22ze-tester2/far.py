"""far.py: a 60 m walked line on flat sand, seen from its start, behind, 45 and 90 m to the side, and 3 shots while walking"""
import b,sys,subprocess
S="s-28a000000009"; P="call static:RD306"
L=["setting views.lines.behind HIDDEN","set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._extraCfg.Value null","set static:Cheats GodMode true","select "+S,"restart "+S,"waitidle 20","wait 1.5","axis Vertical 1 12"]
for i in range(6): L+=["axis Horizontal 0.4 0.9","wait 0.9","axis Horizontal -0.4 0.9","wait 0.9"]
L+=["release all","restart "+S,"waitidle 20","wait 1.5",P+"Li Line ref C:/ForestCopies/t28/out/far.txt","shot q0","axis Vertical 1 3","wait 1","shot q1","wait 0.4","shot q2","wait 0.4","release all","tp 1300 47 -491 180","wait 2","shot q3","wait 0.3","tp 1300 60 -446 180","wait 1.2","shot q4","player","wait 0.3"]
for c,r in b.run("\n".join(L),90):
    t=" ".join(r)
    if "Li " in c or c=="player" or "rror" in t: print(c[-30:],t.split("returned")[-1][:260])
subprocess.run([sys.executable,"img.py","../out/far.jpg","640","q0","q1","q2","q3","q4"])

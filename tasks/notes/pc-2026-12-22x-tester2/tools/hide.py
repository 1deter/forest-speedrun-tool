"""hide.py <n> cave|surf RESPAWN|"STAY DEAD" row|key|none [away s] [play s]: plain RESTART's places, WATCH, then the places after it"""
import b,sys,re
n,k,mode,how=sys.argv[1:5]; away=float(sys.argv[5]) if len(sys.argv)>5 else 0; play=float(sys.argv[6]) if len(sys.argv)>6 else 8
P="call static:RD"+n; E=P+"Ew "; S={"cave":"s-17a000000002","surf":"s-16a000000001"}[k]; M="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
W={"row":P+"Rep Watch C:/ForestCopies/t21/runs/h%s.run %s"%(k,S),"key":"call %s.ToggleReplayCamera"%M,"none":P+"Rep Watch C:/ForestCopies/t21/runs/none%s.run %s"%(k,S)}[how]
g=3 if k=="cave" else 14
L=["set static:Cheats GodMode true","setting game.enemies "+mode,"restart "+S,"wait %d"%g,E+"Tag plain1","restart "+S,"wait %d"%g,E+"Tag plain2",E+"Diff plain1 plain2"]
if away: L+=["wait %.1f"%away,E+"Tag away",E+"Diff plain2 away"]
L+=[E+"On %s_%s_%s"%(k,mode.replace(" ","_"),how),P+"Hf Snap",W,"wait 0.4","shot e0","wait %.1f"%play,"shot e1",E+"Tag mid",P+"Hf Cmp mid",P+"Rep State","call %s.ToggleReplayCamera"%M,E+"Tag end",P+"Hf Cmp end",E+"Diff mid end",E+"Diff plain2 end","wait 0.5","shot e2","wait 8",E+"Tag later",E+"Diff end later",P+"Hf Cmp later","shot e3",E+"Off"]
for c,r in b.run("\n".join(L),115):
    r=[x for x in r if not x.startswith("ok (") and "__done" not in x and "screenshot" not in x]
    if c.startswith(("wait","shot","echo")) and not r: continue
    if "Tag" in c or c.startswith("set "): continue
    print(c.split("RD"+n)[-1][:46],"|",re.sub(r"\w+\(\) returned ","",re.sub(r"^.*? returned ",""," / ".join(r)))[:700])

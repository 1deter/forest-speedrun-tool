"""own2.py full|early: the watcher's own burning axe while a run with a burning axe is watched. full = pause, go on, ESC, put away; early = WATCH while the axe is still being lit"""
import wp,sys,quick,os,re
k=sys.argv[1]; S="s-7e572a000001"; I="call static:TheForest.Utils.LocalPlayer Inventory."; F="call static:RD546Fs "; O="C:/ForestCopies/x3/out/"; C="set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._clock.Paused "
pos=os.path.getsize(quick.LOG); f=O+"own2_%s.txt"%k
L=["set static:Cheats GodMode true","call static:RD546Hp World true","select "+S,"restart "+S,"waitidle 20","wait 1",I+"AddItem 80 1 true false null",I+"Equip 80 false","wait 2","set static:TheForest.Utils.LocalPlayer Inventory.RightHand.ActiveBonus BurningWeapon",F+"Cloth","wait 0.2",F+"On "+f,"press Lighter 4","wait 2.5","hold Lighter 1.2"]
W="R.Watch C:/ForestCopies/x3/runs/fire2b.run "+S
if k=="full": L+=["wait 4","shot o1",F+"Note watch",W,"R.View FirstPerson","wait 2.5","shot o2",F+"Note pause",C+"true","wait 1.5",F+"Note play",C+"false","wait 4.5","shot o3",F+"Note esc","R.Stop","wait 2.5","shot o4",F+"Note stash",I+"StashEquipedWeapon false","wait 2","shot o5"]
elif k in ("71","43"):
    i=L.index(I+"AddItem 80 1 true false null"); L=L[:i]+[I+"StashEquipedWeapon false",I+"AddItem %s 2 true false null"%k,I+"Equip %s false"%k,"wait 2.5",F+"On "+f,"hold Lighter 1.2" if k=="71" else "press Fire1 3","wait 3","shot m%s0"%k,F+"Note watch",W,"R.View FirstPerson","wait 2.5","shot m%s1"%k,F+"Note esc","R.Stop","wait 2","shot m%s2"%k,F+"Note stash",I+"StashEquipedWeapon false","wait 2"]
else: L+=["wait 1.75",F+"Note watch",W,"R.View FirstPerson","wait 2.5",F+"Note pause",C+"true","wait 1.5",F+"Note play",C+"false","wait 3","shot o6",F+"Note esc","R.Stop","wait 2.5","shot o7",F+"Note stash",I+"StashEquipedWeapon false","wait 1.5"]
for c,t in wp.go("\n".join(L+[F+"Off"]),60,True):
    if "rror" in t or "Cloth" in c or "Watch" in c or "Paused" in c: print(c[-50:],"=>",t[:200])
for l in open(f):
    if "lighter_on" not in l: print(re.sub(r"rt \d+(\d\d\.\d+)",r"\1",l.strip())[:150])
for l in quick.log_since(pos).splitlines():
    if re.search(r"Replay sounds: (the watcher|of the held)|xception",l): print("LOG",l[:260])

"""or1.py: T-1691 step 2: 55 s of an official new-game run, run file alone: walk, jump, crouch, swing, lighter, seven items each held for the first time; then Cave 5's door ends it"""
from h import *; import json
I_="call static:TheForest.Utils.LocalPlayer Inventory."
EL="get static:UnityEngine.Time realtimeSinceStartup"
p=os.path.getsize(q.LOG); print(R(["newrun e2e-new-game"],60)[-120:-60]); t0=time.time()
while time.time()-t0<90 and not log(p,r"attempt \d+ started|refused"): time.sleep(.3)
time.sleep(5); print("\n".join(x[:260] for x in log(p,"Replay runner|refused|clock started|not recorded|could not be listed")))
T0=time.time(); shots=[]
def do(n,*c): R(list(c)+["shot or_"+n]); shots.append((n,round(time.time()-T0,1)))
do("walk","axis Vertical 1 2","wait 1.5"); do("jump","press Jump","wait .35"); R(["wait 1.5","hold Crouch 1.5","wait .8"]); do("crouch"); R(["wait 1.2"])
R(["press Lighter","wait 2"]); do("lighter")
for i in(80,57,53,56,71,79,180): R([I_+"AddItem %d 1 true false null"%i,I_+"Equip %d false"%i,"wait 1.6"]); do("i%d"%i); print(i,re.findall(r"\] (\d+)",R([q.HELD]))); R(["press Fire1","wait 1.8"])
R([I_+"StashEquipedWeapon false","axis Vertical 1 3","wait 3.2"]); print("t %.1f"%(time.time()-T0)); json.dump(shots,open("or1.json","w"))
from fin import fin; fin()
print("\n".join(x[:400] for x in log(p,"Replay runner|refused|finished|Run mode|not recorded|could not be listed|xception")))

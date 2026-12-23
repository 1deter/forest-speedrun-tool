"""t79.py <label> [short]: T-1079 step 2 in the open official run: walk, sprint, jump, crouch, axe, lighter, weapons, the real mouse, under water; ends at the cave door"""
from h import *
lab=sys.argv[1]; short=len(sys.argv)>2; EL="get BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"
INV="call static:TheForest.Utils.LocalPlayer Inventory."; T={}
def el(): t=R([EL]); m=re.search(r"Elapsed = ([\d.]+)",t); return float(m.group(1)) if m else t[-120:]
def do(n,*c): T[n]=el(); t=R(list(c)); [print(n,l[:140]) for l in t.splitlines() if "error" in l]
do("give",INV+"AddItem 80 1 true false null",INV+"AddItem 57 1 true false null")
def leg(i,yaw):
    do("walk%d"%i,"axis Vertical 1 2","axis Mouse_X %s 1"%yaw,"wait 2.1"); do("sprint%d"%i,"axis Vertical 1 2","press Run 150","wait 2.1")
    do("jump%d"%i,"press Jump","wait 1.4"); do("crouch%d"%i,"press Crouch 60","wait 1.4")
leg(0,.5)
do("axe",INV+"Equip 80 false","wait 1.2"); S("t79_axe",None,600); do("swing","press Fire1","wait 1","press Fire1","wait 1")
if not short:
    front(); T["mouse"]=el(); move(40,12,0); move(40,-12,3); move(30,0,-6); move(20,0,6)
    do("lighter","press Lighter","wait 2.5"); S("t79_lighter",None,600); do("w1",INV+"Equip 57 false","wait 1.5"); S("t79_w1",None,600); do("w2",INV+"Equip 80 false","wait 2")
    leg(1,-.5); do("w3",INV+"Equip 57 false","wait 1.5"); do("swing2","press Fire1","wait 1.2","press Fire1","wait 1.2"); leg(2,.4)
    do("water","set player Transform.position 690,36,-320","wait 2","axis Vertical 1 2","wait 3"); S("t79_water",None,600); do("water_end","player")
print("end",el(),T); import json; json.dump(T,open("t79_%s.json"%lab,"w"))
from endc import end; end(lab)

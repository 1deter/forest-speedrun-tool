"""old4.py <spot> <tag>: old spot; W to the start, stick by AddItem, W to the end"""
from h import *
T="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
I_="call static:TheForest.Utils.LocalPlayer Inventory."
def st(l): 
    t=R(["get %s._timer.Run.Elapsed"%T,"get %s._timer.Run.Splits.Count"%T,"get static:UnityEngine.Time timeScale","get player Transform.position"]); print("%-22s"%l,re.findall(r" = (.*?)  \(",t))
sp,tag=sys.argv[1:3]; p=os.path.getsize(q.LOG)
R([I_+"RemoveItem 57 5 true false","wait .5"]); print(R([I_+"AmountOf 57 false"])[-160:])
R(["select "+sp,"restart "+sp,"wait 1.2"]); st("restart"); time.sleep(.5); st("still waiting"); S(tag+"0",w=900)
if sp=="zzman": key("58"); time.sleep(.3); st("after F12")
key("11",.75); st("walked 0.75 s"); time.sleep(.5); st("0.5 s later"); 
R([I_+"Equip 57 false","wait .8"]); st("stick equipped"); R([I_+"StashEquipedWeapon false","wait .8"]); st("put away")
R([I_+"AddItem 57 1 true false null","wait .3"]); st("stick added"); S(tag+"1",w=900)
R([I_+"AddItem 57 1 true false null","wait .3"]); st("second stick")
dn("11"); t0=time.time()
while time.time()-t0<2: time.sleep(.05)
up("11"); time.sleep(.3); st("walked to the end"); S(tag+"2",w=900); time.sleep(2)
print("\n".join(x[:220] for x in log(p,"Run 'zz|zz-|Restart|split|xception|\\[Error")))

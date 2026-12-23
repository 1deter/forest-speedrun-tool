from h import *
PR="static:ForestOverlay.Game.BuildProbe "
R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","tab close"])
for k,x,z in (("WallEx",641,-681),("Cross",650,-677)):
    t=R(["call "+PR+"Stand %s %s 0"%(x,z-4),"wait .6","call "+PR+"Make "+k,"wait .5","call "+PR+"Aim %s %s 3"%(x,z),"wait .2","call "+PR+"Place","wait .3","call "+PR+"Build %s %s 6"%(x,z),"wait .5"]); print([l[:160] for l in t.splitlines() if "returned" in l or "error" in l])
R(["call "+PR+"Stand 650 -693 0","wait 1"]); S("built",None,960)
t=R(["type SaveSlotSelectionScreen"]); print(t[-300:]); h=re.search(r"(#-?\d+)",t.split("SaveSlot",1)[1]); 
R(["call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 1.5"]); t=R(["type SaveSlotSelectionScreen"]); h=re.findall(r"(#-?\d+)  ",t); print(h); print(R(["call %s SaveSlotSelectionScreen.OnSlotSelection Slot1"%h[-1],"wait 6"])[-300:])

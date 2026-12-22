from fly import *
b=open("BASE").read(); PR="BepInEx_Manager OverlayPlugin._host._modules[practice]"
if isOn(): key("4A")
R(["restart "+b,"wait .6"])
for f in ("AnimControl.onRope","AnimControl.cliffClimb","FpCharacter.SailingRaft","FpCharacter.Sitting"):
    R(["set %s %s true"%(LP,f)]); p=os.path.getsize(q.LOG); key("4A"); time.sleep(.25); print(f,isOn(),log(p,"oclip")); R(["set %s %s false"%(LP,f)]); 
    if isOn(): key("4A")
nc(); flyto(453.55,74.5,-9.7); land("rock",look=(230,0))
t=R(["find Cabin 250 max=4","find House 250 max=4","find Shelter 250 max=5","find Built 250 max=5","find Tent 200 max=4"]); print("\n".join(l[:140] for l in t.splitlines() if l.startswith("#")))

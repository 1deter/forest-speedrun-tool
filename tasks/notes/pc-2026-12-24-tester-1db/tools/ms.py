"""ms.py: a real save with the replay at its far end, both probes on, that save loaded, against the slot before"""
import sys,subprocess; from bk import *
ld=lambda:(print(subprocess.run([sys.executable,"ld0.py"],capture_output=True,text=True).stdout.strip().split("\n")[-1]),R(["set static:Cheats GodMode true","set static:Cheats NoEnemies true","go zzr","wait 4","select zzr"]))
du=lambda n:(R(["call static:JSONLevelSerializer SerializeLevelToFile zd_"+n]),snap(n),z("call static:Zv1 Things %s/../z10/th_%s.txt"%(O,n)))
z("call static:Zt1 Arm %s"%sys.argv[1],"call static:Zu1 Arm %s"%sys.argv[1],show=False)
ld(); du("ms0"); m=mark(); watch(); play()
while float(G(M+"._clock.T"))<18: time.sleep(.2)
play(True)
F=os.path.expanduser(r"~\AppData\LocalLow\SKS\TheForest\0\SinglePlayer\Slot1\__RESUME__"); a=os.path.getmtime(F)
R(["call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 1.5"]); h=re.findall(r"^(#-?\d+)  ",R(["type SaveSlotSelectionScreen"]),re.M)
z("call %s SaveSlotSelectionScreen.OnSlotSelection Slot1"%h[0],"call %s SaveSlotSelectionScreen.OnSlotConfirmed"%h[0],"wait 3")
print("saved",os.path.getmtime(F)!=a,"replay on",on(),"T",G(M+"._clock.T"),"cam",G("camera Transform.position"))
esc(); time.sleep(1); since(m,"xception|a save|put back"); ld(); du("ms1"); diff("ms0","ms1"); print(P())

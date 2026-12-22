from bw import *
SZ=lambda w,h:R(["call static:UnityEngine.Screen SetResolution %d %d false"%(w,h),"wait 1"])
R(["set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._x 0"]); p=won("zzl"); R(["set %s.Paused true"%CK])
for w,h in ((1366,768),(1920,1080)):
    SZ(w,h)
    for i,v in enumerate(("FirstPerson","ThirdPerson","Free")):
        R(["call %s.SetView %s"%(PR,v),"wait .3"]); S("b%d%d"%(w,i),crop=(0,int(h*.88),w,h),w=1366,wait=.1)
key(ESC); time.sleep(1); print(log(p,"xception|rror"))

import json; from zl import *
R(["call %s.ToggleReplayCamera"%M]) if on().strip()=="True" else None; time.sleep(1)
z("call static:System.Reflection.Assembly LoadFrom "+O+"/../zu/out/Zu1.dll",show=False); z("set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,show=False)
z("call static:Zt1 Arm true","call static:Zu1 Arm true")
R(["go zzo","wait 3","select zzo"]); watch()
for i in (0,1,3):
    x,zz,T=json.load(open("zg.json"))[i]; seek(T-1.5); play(); time.sleep(9); R(["shot zg_grid%d"%i]); print(i,G("camera Transform.position"),G("static:TheForest.Utils.CullingGrid Instance._circlePosition"))
esc(); time.sleep(1); print("after ESC",G("static:TheForest.Utils.CullingGrid Instance._circlePosition"),P()); z("call static:Zu1 Arm true")

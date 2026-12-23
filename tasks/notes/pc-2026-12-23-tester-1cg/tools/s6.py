from s3 import *
import glob
CNT=["find ForestOverlay_Card"]
pos=os.path.getsize(quick.LOG)
def w(f,sp): print(ask("~Rep Watch %s %s"%(f.replace("\\","/"),sp))[:120])
F="C:/Users/user/AppData/Local/Temp/claude/s/007227396162/scratchpad/keep/ce/20261223_170854_42.275.run.fpk"
A="call static:TheForest.Utils.LocalPlayer Inventory.AddItem 57 1 true false null"
q(["~Rep Stop","wait 1.2","shot e0"]); print("after stop:",val(q(CNT))[:200])
q(["restart s-28a000000008","waitidle 20","wait 1.2","shot e1"],60)
w(F,"s-28a000000008"); time.sleep(4.2); q(["~Rep At 30 FirstPerson 1","wait .3","shot e2","~Rep Stop","wait 1","shot e3",A,"wait .5","shot e4","wait 5"],60); print("after ESC:",val(q(CNT))[:200])
w(F,"s-28a000000008"); time.sleep(1); q(["~Rep At 40.5 FirstPerson 1","set %s._clock.Paused false"%M,"wait 4","shot e5","~Rep Stop","wait 1","shot e6"],60); print("after end:",val(q(CNT))[:200])
strip("e",["after ESC (views)","own, before","in replay 30","after ESC","picked up a stick","at the end (bar)","after the end"],3,"s6",(40,740,1100,1080),560)
log(pos,r"xception|\[Error|\[Warn|lines|no '|not recorded")

from R import *
import sys
pos=os.path.getsize(quick.LOG); F="ForestOverlay.Game.FrameTimer"; FC="get static:UnityEngine.Time frameCount"; RT="get static:UnityEngine.Time realtimeSinceStartup"
A="call static:TheForest.Utils.LocalPlayer Inventory.AddItem 83 1 true false null"
def fps(L): 
    bl=q(L,60); v=[float(re.search(r"= ([\d.E+]+)",val([b]))[1]) for b in bl if b[0] in(FC,RT)]; return 1000*(v[3]-v[1])/(v[2]-v[0])
R0=["tab close","select s-28a000000008","restart s-28a000000008","waitidle 20","wait 1"]
q(R0); idle=fps(["wait .5",FC,RT,"wait 6",FC,RT])
run=fps(R0+["axis Vertical 1 .6","wait .8",FC,RT]+[A,"wait 2"]*3+[FC,RT]); q(["tp 650 95.3 -664 0","wait 2"])
print("frame ms: still, not recording %.2f; recording, 3 lines up %.2f"%(idle,run)); log(pos,"Run memory|xception|\[Error")

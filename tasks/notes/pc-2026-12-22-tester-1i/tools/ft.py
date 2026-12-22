from z import *
MO="BepInEx_Manager OverlayPlugin._host._modules[debugview]"
key(ESC); time.sleep(.6); R(["set %s._brightOn false"%MO,"set %s._brightLevel 60"%MO,"set %s._brightCfg.Value 60"%MO,"tp 428 78.48 -4","wait 2","set static:TheForestAtmosphere Instance.TimeOfDay 300"]); time.sleep(4)
print("noclip",isOn(),"vsync",G("static:UnityEngine.QualitySettings vSyncCount"),"cap",G("static:UnityEngine.Application targetFrameRate"),P())
F="get static:UnityEngine.Time frameCount"; T="get static:UnityEngine.Time realtimeSinceStartup"
from collections import defaultdict; r=defaultdict(list)
for k in range(3):
    for m in("none","bright","noclip"):
        R(["set %s._brightOn %s"%(MO,"true" if m=="bright" else "false")]); 
        if isOn()!=(m=="noclip"): key("4A")
        time.sleep(1); v=[float(x) for x in re.findall(r" = ([\d.]+)",R([F,T,"wait 5",F,T]))]; r[m].append(round(1000*(v[3]-v[1])/(v[2]-v[0]),3))
if isOn(): key("4A")
R(["set %s._brightOn false"%MO]); print(dict(r))

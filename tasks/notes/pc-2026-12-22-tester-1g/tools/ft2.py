"""frame time: standing at the forest spot, overlay closed / open (Practice tab), replay paused"""
from z import *
from collections import defaultdict
R(["set BepInEx_Manager OverlayPlugin._host._modules[displaymode]._borderless.Value false","call static:UnityEngine.Screen SetResolution 1920 1080 false","tab close","tp 428 78.48 -4","wait 2","set static:TheForestAtmosphere Instance.TimeOfDay 300","set static:Cheats GodMode true"]); time.sleep(3)
print([G("static:UnityEngine.Screen "+k) for k in("width","height")],"vsync",G("static:UnityEngine.QualitySettings vSyncCount"),"cap",G("static:UnityEngine.Application targetFrameRate"),P())
F="get static:UnityEngine.Time frameCount"; T="get static:UnityEngine.Time realtimeSinceStartup"; GC="call static:System.GC CollectionCount 0"
r=defaultdict(list)
def m(l,s=4):
    t=R([F,T,"wait %d"%s,F,T]); v=[float(x) for x in re.findall(r" = ([\d.]+)",t)]; r[l].append(round(1000*(v[3]-v[1])/(v[2]-v[0]),3))
for k in range(4):
    m("closed"); R(["tab practice","wait .5"]); m("practice"); R(["tab close","wait .8"])
S("ft-"+(sys.argv[1] if len(sys.argv)>1 else "x"),w=800); print(sys.argv[1:],dict(r))

"""ft3.py <tag>: mean frame ms standing, and in a paused replay (chase, the player's model); interleaved"""
from wt import *
from collections import defaultdict
RES(1920,1080); R(["set static:TheForestAtmosphere Instance.TimeOfDay 300","select zzt73","tab close","wait .5"]); r=defaultdict(list)
F="get static:UnityEngine.Time frameCount"; T="get static:UnityEngine.Time realtimeSinceStartup"
def m(l,s=5):
    v=[float(x) for x in re.findall(r" = ([\d.]+)",R([F,T,"wait %d"%s,F,T]))]; r[l].append(round(1000*(v[3]-v[1])/(v[2]-v[0]),3))
R(["tp 861.3 86.64 618.8 90","wait 1.5"])
for k in range(3):
    m("play"); R(["tab practice","wait .4"]); has_watch() or ck(630,206); time.sleep(.3); assert has_watch(); ck(800,510); time.sleep(1); key("39"); time.sleep(.3)
    if k==0: S("ft-"+sys.argv[1],w=900)
    m("replay"); key(ESC); time.sleep(1.2)
print(sys.argv[1],"vsync",G("static:UnityEngine.QualitySettings vSyncCount"),"cap",G("static:UnityEngine.Application targetFrameRate"),dict(r))

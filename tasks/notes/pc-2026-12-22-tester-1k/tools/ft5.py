"""ft5.py <tag> [attr]: as ft3, one paused replay; with attr (bool field path) also the wire figure, interleaved"""
from wt import *
from collections import defaultdict
RES(1920,1080); R(["set static:TheForestAtmosphere Instance.TimeOfDay 300","select zzt73","tab close","wait .5","tp 861.3 86.64 618.8 90","wait 1.5"]); r=defaultdict(list)
F="get static:UnityEngine.Time frameCount"; T="get static:UnityEngine.Time realtimeSinceStartup"
def m(l,s=4):
    v=[float(x) for x in re.findall(r" = ([\d.]+)",R([F,T,"wait %d"%s,F,T]))]; r[l].append(round(1000*(v[3]-v[1])/(v[2]-v[0]),3))
a=sys.argv[2] if len(sys.argv)>2 else None; on,off=(sys.argv[3:5] if a else (0,0))
for k in range(3):
    m("play"); R(["tab practice","wait .4"]); has_watch() or ck(630,206); time.sleep(.2); assert has_watch(); ck(800,510); time.sleep(1); key("39"); time.sleep(.3)
    m("replay")
    if a: R(["set %s %s"%(a,off),"wait .5"]); k==0 and S("ft5-wire-"+sys.argv[1],w=900); m("wire"); R(["set %s %s"%(a,on)])
    key(ESC); time.sleep(1)
print(sys.argv[1],dict(r))

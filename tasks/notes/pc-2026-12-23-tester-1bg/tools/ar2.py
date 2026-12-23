"""ar2.py <tag> <hold seconds...>: W held <hold> s from the wait (finish at about 1.1 s, auto-restart 0.4 s later)"""
from h import *
T="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
Q=["get static:UnityEngine.Time timeScale","get %s._restartHold"%T,"get %s._timer.Run.Elapsed"%T,"get player Transform.position"]
def st(): return [x[:60] for x in re.findall(r" = (.*?)  \(",R(Q))]
tag=sys.argv[1]
for i,h in enumerate(map(float,sys.argv[2:])):
    R(["restart zzo","wait .7"]); p=os.path.getsize(q.LOG); dn("11"); t=time.perf_counter()
    while time.perf_counter()-t<h: time.sleep(.001)
    up("11"); time.sleep(.45); a=st(); S("%s%d"%(tag,i),w=700,wait=.02); time.sleep(.7); b=st()
    odd=a[0]!="0" and a[-2]==b[-2]
    print("hold %.3f"%h,a,b,"<<< ODD" if odd else "")

"""cw2.py <wait after restart>: WATCH the cave walk in THIRD PERSON: camera angle and place against the runner's, grabs"""
from lt import *
w=float(sys.argv[1]); tag=sys.argv[2]
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
R(["select zzcx","restart zzcx","wait %s"%w]); p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR])
while not log(p,"Replay camera: on"): time.sleep(.1)
centre(); R(["call %s.SetView ThirdPerson"%PR]); g=Grab(); a,t=clk(); off=t-a; print("cave",G("%s IsInCaves"%LP))
while True:
    x=R(["get %s.T"%CK,"get camera Transform.position","get camera Transform.eulerAngles"]); T=float(re.search(r"T = ([\d.]+)",x).group(1)); print("%.1f"%T,re.findall(r" = (\([^)]*\))",x))
    if T>21.5: break
    time.sleep(.8)
g.end(tag,off); key(ESC); time.sleep(.8); print("\n".join(l[:200] for l in log(p,"Held|could not|xception|rror|camera: (on|off)")))

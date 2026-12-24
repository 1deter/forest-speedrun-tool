from x_pic import *
"""y_bl.py tod yaw: the game's own blood burst 2.5 m ahead, frozen while in the air"""
import math
try:
    dlls(); A=re.search(r"#-?\d+",R("type TheForestAtmosphere 9000 all")[0].lines[0]).group(0); H=re.search(r"#-?\d+",R("type TheForest.Utils.Prefabs 9000 all")[0].lines[0]).group(0)
    y=float(ARG[1]); r=math.radians(y); R("tab close","set %s TheForestAtmosphere.TimeOfDay %s"%(A,ARG[0]),probe("Stand",652,-690,y),"wait 1.5"); p=G.pos(); print(p)
    c=[float(q) for q in re.findall(r"-?\d+\.?\d*",R("get camera Transform.position")[0].lines[0].split("=")[1])[:3]]
    at="%.2f,%.2f,%.2f"%(c[0]+2.2*math.sin(r),c[1]+.1,c[2]+2.2*math.cos(r)); b=[]
    for k in range(3): b+=["call %s Prefabs.SpawnBloodHitPS %d %s 0,0,0"%(H,k%2,at)]
    for q in R(*b,"wait .12","set static:UnityEngine.Time timeScale 0"): print(q.cmd[:70],q.error or q.lines[:1])
    pic("blood"+ARG[0],"ParticlesInMainCamera")
finally: thaw()

from x_pic import *
"""y_pic.py tag:x,y,z,yaw,pitch ... : runner put there, world frozen at once, ParticlesInMainCamera (or KEY=) on / off / on"""
K=os.environ.get("KEY","ParticlesInMainCamera"); W_=os.environ.get("W",".5")
try:
    R("tab close")
    for a in ARG:
        k,v=a.split(":"); x,y,z,w,p=map(float,v.split(","))
        R("tp %.2f %.2f %.2f %.0f"%(x,y,z,w),"wait "+W_,"set camera Transform.localEulerAngles %.0f,0,0"%p,"set static:UnityEngine.Time timeScale 0"); print(G.pos()); pic(k,K); thaw()
finally: thaw()

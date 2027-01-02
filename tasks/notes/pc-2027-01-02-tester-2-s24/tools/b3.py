# where does a sled go? each place, heading; the axis, then the real W
import math
me=lambda:nums(g.run("get static:TheForest.Utils.LocalPlayer Transform.position")[0])
def try_(px,pz,yaw):
    b=BB; g.run("release all","press Take","wait 0.6"); b.clean(r)
    w=b.put(r,"LogSled",px,pz,back=8)
    if w: show(px,pz,"not built",w); return None
    f_=b.of(r,"activateSledPush",px,pz,9)
    if not f_: show("no trigger"); return None
    h,at=f_[0]; a=math.radians(yaw)
    g.run(b.ALL.probe("Stand",at[0]-1.5*math.sin(a),at[2]-1.5*math.cos(a),yaw),"wait 0.8","call %s activateSledPush.enableSled"%h,"wait 1.8",errors_ok=True)
    p=me(); g.run("axis Vertical 1 2.5","wait 2.6"); q=me(); r.shot("sl-%d-%d"%(px,yaw)); show((px,pz,yaw),"axis moved",round(math.hypot(p[0]-q[0],p[2]-q[2]),1))
    return h
show("first",F.X,F.Y,F.Z,"end",F.END)
for v in ((654,-729,180),(636,-729,90),(654,-711,90)): try_(*v)

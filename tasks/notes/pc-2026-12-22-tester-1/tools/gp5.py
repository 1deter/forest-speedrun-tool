"""gp5.py <blueprint> <n>: Full loads of its spot; the blueprint line of the log and the icons"""
from gp import *
import time
bp=sys.argv[1]; s=open("GP_"+bp).read(); C="BepInEx_Manager OverlayPlugin._host._modules[practice]._current"
q.bridge(["restart "+s,"set %s.StartRestoreWithLoad true"%C])
for i in range(int(sys.argv[2])):
    p=os.path.getsize(q.LOG); a=time.time()
    t=q.bridge(["restart "+s,"wait 1"]+rd()+["get %s Create._currentGhost"%LP,"shot full-%s-%d"%(bp,i)],150)
    L=q.log_since(p); print(bp,i+1,"%.0f s"%(time.time()-a),show(t),"|",re.findall(r"after the load: (blueprint[^\n]{0,110})",L),"| in place" if "in place: done" in L else "| full load",[l[:200] for l in L.splitlines() if "Exception" in l][:3],flush=True)
q.bridge(["set %s.StartRestoreWithLoad false"%C])

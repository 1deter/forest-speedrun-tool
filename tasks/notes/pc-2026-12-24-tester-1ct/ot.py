"""ot.py: trees near a runner 700 m from the watcher: far views on, off, on again; 4 s at the place"""
from zl import *
import glob
d=glob.glob(O+"/*_24.968.run*")[0]; print("watcher",P())
for n,v in(("on","true"),("off","false"),("on2","true")):
    R(["set %s._farViewsCfg.Value %s"%(M,v)]); z("call static:Zs1 Watch "+d,"wait 2",show=False); seek(3); play(); time.sleep(4); play(True); R(["wait .3","shot ot_"+n]); print(n,on(),G(M+"._clock.T"),G("camera Transform.position")); esc(); time.sleep(1.5)

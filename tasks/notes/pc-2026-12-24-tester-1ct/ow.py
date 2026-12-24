"""ow.py: the official run's replay, shots at the run's own shot times"""
from zl import *
import glob
z("call static:System.Reflection.Assembly LoadFrom "+O+"/../mp/zs/out/Zs1.dll","set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,show=False)
f=glob.glob(os.path.join(os.path.dirname(q.DIR),"runs","newgame-e2e-new-game","*_60.177.run*"))[0]; dst=O+"/own60.run.fpk"; import shutil; shutil.copy(f,dst)
cheat(); m=mark(); print(z("call static:Zs1 Watch "+dst,"wait 3",show=False)[-160:]); print("cam",on(),G(M+"._clock.Duration")); play(True)
for n,t in zip("walk jump crouch lighter i80 i57 i53 i56 i71 i79 i180 sw80".split(),(7.78,9.35,13.08,17.93,20.96,26.22,31.47,36.73,41.98,47.24,52.5,21.35)):
    seek(t-1.0); play(); t0=time.time()
    R(["wait .8"]); 
    while float(G(M+"._clock.T"))<t-.03 and time.time()-t0<5: pass
    play(True); R(["shot ow_"+n]); print(n,G(M+"._clock.T"),end="; ")
esc(); since(m,"Replay runner|xception|not shown|could not|missing")

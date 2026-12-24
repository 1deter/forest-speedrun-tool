from zl import *
D=O+"/.."
for p in ("mp/zp/out/Zp1.dll","mp/zr/out/Zr1.dll","mp/zs/out/Zs1.dll","zt/out/Zt1.dll"): z("call static:System.Reflection.Assembly LoadFrom "+D+"/"+p,show=False)
z("set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,show=False)
spots(); cheat(); z("call static:Zt1 Arm false","call static:Zt1 Toggles %s/../z10/toggles.txt"%O)

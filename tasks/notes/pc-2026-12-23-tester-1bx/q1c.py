from q1a import *
CV="get static:TheForest.Utils.LocalPlayer ActiveAreaInfo._currentCave"; IC="get static:TheForest.Utils.LocalPlayer IsInCaves"
def w(l): print(l,P(),V(R([CV]),"_currentCave"),V(R([IC]),"IsInCaves"),flush=True)
w("now"); p=pos(); R(["restart zzl","waitidle 20","wait .5"]); w("cave spot")
R(["restart s-28a000000008","waitidle 20","wait 1"]); w("surface spot from cave"); time.sleep(1); w(" +1s")
R(["tp 0 100 0"]); 
for i in range(4): time.sleep(1.2); w("sinkhole %d"%i)
R(["restart s-28a000000008","waitidle 20","wait 1"]); w("surface spot from sinkhole"); time.sleep(1); w(" +1s")
time.sleep(2); print(L(p,"ave|errain|estart|xception",25,170))

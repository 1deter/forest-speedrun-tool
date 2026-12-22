import sys
from mk import mk
import quick as q
q.bridge(["tp 428 78.48 -4","wait 2"])
i=mk(sys.argv[1],[],None); open("BASE","w").write(i); print(i)
print(q.bridge(["restart "+i,"wait 1.5","shot base-"+sys.argv[1],"wait 0.3","call BepInEx_Manager OverlayPlugin._host._modules[savestates]._bridge.HeldIds","anim"])[:2500])

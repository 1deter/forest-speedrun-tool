from h import *
from p3 import pos,crop
f=lambda k:V(R(["get BepInEx_Manager OverlayPlugin._host._modules[runtimer].%s.Value"%k]),"Value")or R(["get BepInEx_Manager OverlayPlugin._host._modules[runtimer].%s.Value"%k])
R(["setting edit.timer.look PANEL","setting edit.timer.backdrop 50","wait .8","setting edit.timer.look COMPACT","setting edit.timer.backdrop 30","wait .8"])
print("P",f("_panelOpacity"),"C",f("_compactOpacity"))
R(["setting edit.timer.look PANEL","wait .3"]); print(R(["setting edit.timer.backdrop"])[:120]); R(["setting edit.timer.look COMPACT","wait .3"]); print(R(["setting edit.timer.backdrop"])[:120])
# quick: move and switch at once
R(["setting edit.timer.backdrop 40","setting edit.timer.look PANEL","setting edit.timer.backdrop 60","wait .9"]); print("held move: P",f("_panelOpacity"),"C",f("_compactOpacity"))
pos(2035,50); R(["tab practice","wait .5"]); cl(1186,44); time.sleep(.6); S("e0")

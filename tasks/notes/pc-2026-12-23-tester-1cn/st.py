from br import *; import sys
P="BepInEx_Manager OverlayPlugin._host._modules[gamefixes].Perf"
c=["set static:ForestOverlay.Game.FrameTimer SpikeMs %s"%sys.argv[1]]+["call %s.Toggle %s"%(P,n) for n in sys.argv[2:]]+["call %s.IsOn %d"%(P,n) for n in (20,30)]+["get %s._fixes[%d].On"%(P,n) for n in (20,30)]
print("\n".join(l[:140] for x in blocks(bridge(c)) for l in x[1] if "done" not in l))

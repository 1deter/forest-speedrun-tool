"""von.py on|off: colliders, triggers, wireframe, trajectory (the module's own switches), black boxes hidden"""
import b,sys
v="true" if sys.argv[1]=="on" else "false"; D="BepInEx_Manager OverlayPlugin._host._modules[debugview]"
b.show(b.run("\n".join(["set %s._draw.ShowColliders %s"%(D,v),"set %s._draw.ShowTriggers %s"%(D,v),"call %s._draw.RefreshSoon"%D,"call %s.SetWireframe %s"%(D,v),"set %s._trajectoryOn %s"%(D,v),"set BepInEx_Manager OverlayPlugin._host._modules[caveblockers]._hideCfg.Value %s"%v]),20))

from p507 import *
def st7(): return [G(M+"."+x) for x in ("_view","_labelCount","_pickedCount","_clock.T")]+[G("camera Transform.position")]
R(["set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._ghostCfg.Value true","call %s.Reload"%PR,"select zz-e","go zz-e","wait 2"])
R(["call %s.ToggleReplayCamera"%M,"wait 1.5","set %s._clock.Paused true"%M,"set %s._clock.T 13.6"%M,"wait 1.2"]); print(G(M+"._camOn"),st7()); S("L0",w=1100)

from tint import *; from r2b import R_
if G.get(P,S.M+"._camOn")=="True": R_("call %s %s.ToggleReplayCamera"%(P,S.M),"wait 2")
R_("press Esc","wait .8",click('"HudGui/PauseMenu/Panel - Main/Button - Options"'),"wait .9",click(D%"Display/Button - GamePlay"),"wait .7","set %s UIPopupList.value 0"%TI,"set %s UISlider.value 0"%OP,"wait .5","press Esc","wait .8","press Esc","wait .8")
print([l.strip() for l in G.run("fields static:PlayerPreferences")[0].lines if re.search("GhostTintNum|GhostTintOpacity =|ShowOverlay|IconsGroup",l)])
G.run("call static:UnityEngine.Screen SetResolution 2560 1664 false","wait 1")

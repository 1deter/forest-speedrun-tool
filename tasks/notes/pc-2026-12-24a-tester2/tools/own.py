"""own.py: opens the own OPTIONS, each page, puts the three sliders back"""
import lib; from lib import *
D='"HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/Window/DynamicAspectRatioContainer/%s"'
click=lambda o:"call %s GameObject.SendMessage OnClick"%o; V="UISlider.value"
SL=[(D%"Display/BasicSettings/Option - Contrast/Slider","1"),(D%"GamePlay/Audio/Option - VolumeMusic/Slider","0.0945"),(D%"ControlSettings/Panel - Input/Option - Mouse SMOOTHING/Slider","0")]
s=lambda i:["set %s %s %s"%(SL[i][0],V,SL[i][1]),"wait .3"]
ps=("Graphics","GamePlay","ControlSettings","Keybinding")
r=G.run("press Esc","wait .8",click('"HudGui/PauseMenu/Panel - Main/Button - Options"'),"wait 1",*[click(D%(q+"/Button - Display")) for q in ps],"wait .6",*s(0),click(D%"Display/Button - GamePlay"),"wait .6",*s(1),click(D%"GamePlay/Button - Control settings"),"wait .6",*s(2),click(D%"ControlSettings/Button - Display"),"wait .6","shot own1","press Esc","wait .8","press Esc","wait .8",errors_ok=True)
print([b.error for b in r if b.error]); print(G.get("static:UnityEngine.Time","timeScale"))

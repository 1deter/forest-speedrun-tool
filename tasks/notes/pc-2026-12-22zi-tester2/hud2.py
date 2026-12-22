"""hud2.py <tag>: a real window resize with the finish screen up (1280x720, 1600x900), then Edit HUD at scale 0.75, 1 and 1.2"""
import b,sys
t=sys.argv[1]; U="call BepInEx_Manager OverlayPlugin._host._hud.Settings.Ui.SetReference "; E="set BepInEx_Manager OverlayPlugin._host.Hud.Widgets.Editing "
R=lambda w,h:["call static:UnityEngine.Screen SetResolution %d %d false"%(w,h),"wait 1.2"]
L=R(1280,720)+["shot %sr720"%t,"wait .2"]+R(1600,900)+["shot %sr900"%t,"wait .2"]+R(1920,1080)+[E+"true","wait .8","shot %se100"%t,"wait .2",U+"2560 1440","wait .5","shot %se75"%t,"wait .2",U+"1600 900","wait .5","shot %se120"%t,"wait .2",U+"1920 1080",E+"false","wait .5","tab close","wait .3","shot %sz"%t]
for c,r in b.run("\n".join(L),50):
    if any("rror" in x for x in r): print(c,r[:2])

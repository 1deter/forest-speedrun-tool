"""caps2.py <tag> <ref..>: the finish screen that is up now, at more HUD scales"""
import b,sys
t=sys.argv[1]; U="BepInEx_Manager OverlayPlugin._host._hud.Settings.Ui"
L=["wait .2"]
for r in map(int,sys.argv[2:]): L+=["call %s.SetReference %d %d"%(U,r*16//9,r),"wait .25","shot %s%d"%(t,r),"wait .15"]
b.run("\n".join(L+["call %s.SetReference 1920 1080"%U]),50)

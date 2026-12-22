"""sweep.py <tag> <ref..>: the panel or HUD on screen at each reference height (scale 1080/ref), one shot each"""
import b,sys
t=sys.argv[1]; U="call BepInEx_Manager OverlayPlugin._host._hud.Settings.Ui.SetReference "; L=[]
for r in sys.argv[2:]: L+=[U+"%d %s"%(round(int(r)*16/9),r),"wait .15","shot %s%s"%(t,r),"wait .1"]
for c,r in b.run("\n".join(L+[U+"1920 1080"]),60):
    if "rror" in " ".join(r): print(c,r[:2])

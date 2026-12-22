"""caps.py <tag>: a finish at t16 surf, then the finish screen at many HUD scales (reference heights, set live, not saved): one shot each; caps found by the panel's place, 6x crops; <tag>.jpg"""
import b,sys,json
from PIL import Image,ImageDraw
tag=sys.argv[1]; P="BepInEx_Manager OverlayPlugin._host."; U=P+"_hud.Settings.Ui"
REF=[1080,1440,1200,1280,1350,1536,1600,1152,1300,1050,1024,960,900,864,768,720]
L=["tab close","restart s-16a000000001","waitidle 30","wait 1.5","tp 648 95.3 -685 0","wait 2.5","tp 650 97 -620 180","wait .8","tp 665 96.5 -705 0","wait 1"]
for r in REF: L+=["call %s.SetReference %d %d"%(U,r*16//9,r),"wait .25","shot %s%d"%(tag,r),"wait .15"]
L+=["get %s.F"%U,"call %s.SetReference 1920 1080"%U]
for c,r in b.run("\n".join(L),55):
    if any("rror" in x for x in r): print(c,r[:2])

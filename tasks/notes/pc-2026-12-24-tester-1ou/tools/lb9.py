from p507 import *
print("cam",G(M+"._camOn"),G(M+"._camView"),"flying",G(M+"._replayCam"))
for g in ("false","true"):
    R(["set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._ghostCfg.Value "+g,"call %s._replayCam.Place 650,98.4,-693 7 0 0"%M,"wait 1.2"]); S("G_"+g,w=900); print(g,G(M+"._labelCount"),G("camera Transform.position"))
from PIL import Image
o=Image.new("RGB",(900,1012)); [o.paste(Image.open("../shots/G_%s.jpg"%k),(0,i*506)) for i,k in enumerate(("false","true"))]; o.save("../shots/G.jpg")

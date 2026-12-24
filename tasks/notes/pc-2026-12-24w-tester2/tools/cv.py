import sys; sys.argv=["x","none"]
from lib import *
def say(b):
    for x in b:
        if x.error or x.cmd.startswith("get") : print(x.cmd[-40:],x.lines[:1],x.error)
A="get static:TheForest.Utils.LocalPlayer ActiveAreaInfo._currentCave"; PO="get player Transform.position"


G.run("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t72/go/out/Go1.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear")
say(G.run("call static:Go1 To -186.83 53.45 1011.40 37.8","wait .5","axis Vertical 1 3","wait .8","press Take","wait .8","press Take","wait .8","press Take","wait 7",A,PO,"shot c3",errors_ok=True))
shots(Path("C:/ForestCopies/t72/shots"),["c3"])
from PIL import Image
S=Image.new("RGB",(1920,360))
for k in (3,): S.paste(Image.open("../shots/c%d.png"%k).convert("RGB").resize((640,360)),((k-1)*640,0))
S.save("../shots/s.jpg",quality=80)

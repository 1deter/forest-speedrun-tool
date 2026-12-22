import b
from PIL import Image
D="BepInEx_Manager OverlayPlugin._host._modules[debugview]"
r=b.run("setting views.replay.camera\nset static:ForestOverlay.Core.WinPx K 1\nget %s._page"%D,20) if 0 else b.run("setting views.replay.camera\nset %s._page 2\nsetting views.replay.ghost FIGURE"%D,20)
for c,x in r: print(c[-40:]," / ".join(x)[:260])
L=[];n=[]
for o in (100,50):
    for v in ("CHASE","TOP","FIRST PERSON","FREE"):
        k="w%d"%len(n); n.append(k); L+=["setting views.replay.camera "+v,"setting views.replay.opacity %d"%o,"wait 2.3","shot "+k,"wait 0.2"]
L+=["setting restore"]
for c,x in b.run("\n".join(L),90):
    if "rror" in " ".join(x): print(c," / ".join(x)[:200])
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
O=Image.new("RGB",(4*475,2*510))
for i,k in enumerate(n):
    im=Image.open(B+"\\"+k+".png").convert("RGB"); 
    if i==0: im.resize((960,540)).save("../out/w0full.jpg",quality=80)
    c=im.crop((1262,245,1762,785)); h=c.crop((140,60,360,500)).convert("L").histogram(); t=sum(h)
    print(k,"over250 %.1f%% over60 %.1f%% over20 %.1f%%"%(100*sum(h[250:])/t,100*sum(h[60:])/t,100*sum(h[20:])/t)); O.paste(c.resize((475,510)),((i%4)*475,(i//4)*510))
O.save("../out/prev.jpg",quality=85)

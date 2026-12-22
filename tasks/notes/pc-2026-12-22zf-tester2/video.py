"""video.py <spot> <HIDDEN|FAINT> <frames> <tag>: a slow walk along the run line, every frame kept (30 fps game time); per-frame line pixels"""
import b,sys,os,glob
from PIL import Image
S,h,N,tag=sys.argv[1],sys.argv[2],int(sys.argv[3]),sys.argv[4]
B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
[os.remove(f) for f in glob.glob(B+r"\vf*.png")]
L=["setting views.lines.behind "+h,"set BepInEx_Manager OverlayPlugin._host._modules[practicerun]._extraCfg.Value null","select "+S,"restart "+S,"waitidle 20","wait 1.5","axis Vertical 0.6 60","wait 0.3","set static:UnityEngine.Time timeScale 0.1"]+["shot vf%03d"%i for i in range(N)]+["release all","set static:UnityEngine.Time timeScale 1","player"]
for c,r in b.run("\n".join(L),75):
    if "rror" in " ".join(r) or c=="player": print(c," ".join(r)[:200])
F=sorted(glob.glob(B+r"\vf*.png")); print(len(F),"frames")
import numpy as np
ims=[]; cnt=[]
for f in F:
    m=Image.open(f).convert("RGB").crop((480,480,1440,1080)); a=np.asarray(m).astype(int)
    cnt.append(int(((a[...,2]>a[...,0]+25)&(a[...,2]>150)&(a[...,1]>140)).sum())); ims.append(m.resize((640,400)))
print("line-blue pixels per frame:",cnt)
ims[0].save("../out/%s.gif"%tag,save_all=True,append_images=ims[1:],duration=33,loop=0)
o=Image.new("RGB",(640*4,400*4))
k=len(ims)//2
for i in range(16): o.paste(ims[min(k+i,len(ims)-1)],(i%4*640,i//4*400))
o.save("../out/%s.jpg"%tag,quality=85)

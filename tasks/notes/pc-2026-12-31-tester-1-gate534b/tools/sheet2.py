import sys,glob,os,numpy as np
from PIL import Image,ImageDraw
d,out,a,b,step=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4]),int(sys.argv[5])
F=sorted(glob.glob("h/film/%s/*.jpg"%d)); print(len(F)); 
print(" ".join("%d:%s:%.0f"%(i,os.path.basename(f)[4:10],np.asarray(Image.open(f).convert("L"))[130:550,200:950].mean()) for i,f in enumerate(F)))
S=F[a:b:step]; o=Image.new("RGB",(4*400,((len(S)+3)//4)*225))
for i,f in enumerate(S):
    im=Image.open(f).resize((400,225)); ImageDraw.Draw(im).text((150,4),os.path.basename(f)[2:10],fill="yellow"); o.paste(im,(i%4*400,i//4*225))
o.save(out)

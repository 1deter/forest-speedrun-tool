# sh.py out cols w crop(l,t,r,b in fractions or -) names... : pictures of the round, or t130-* of the bridge folder
import sys;from PIL import Image,ImageDraw;from pathlib import Path
out,c,w,crop,*n=sys.argv[1:];c=int(c);w=int(w)
R=sorted(Path("tests/e2e/reports").glob("round35-*"))[-1];B=Path("C:/ForestCopies/t130/bridge")
ims=[]
for k in n:
    p=R/(k+".png"); p=p if p.exists() else B/(k+".png"); m=Image.open(p).convert("RGB")
    if crop!="-":
        f=[float(v) for v in crop.split(",")]; m=m.crop((int(f[0]*m.width),int(f[1]*m.height),int(f[2]*m.width),int(f[3]*m.height)))
    m=m.resize((w,w*m.height//m.width)); ImageDraw.Draw(m).text((6,4),k,fill=(255,0,255)); ims.append(m)
h=ims[0].height;S=Image.new("RGB",(w*c,h*((len(ims)+c-1)//c)))
for i,m in enumerate(ims):S.paste(m,(i%c*w,i//c*h))
S.save("C:/ForestCopies/t130/out/"+out+".jpg",quality=78)

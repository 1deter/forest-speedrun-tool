"""pic.py <out.jpg> <width> <png>[,x,y,w,h]... : crops side by side, scaled"""
import sys,os; from PIL import Image
o,w,*a=sys.argv[1:]; w=int(w); ims=[]
for s in a:
    p,*c=s.split(","); p=p if os.path.exists(p) else r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge\%s.png"%p
    i=Image.open(p).convert("RGB")
    if c: x,y,cw,ch=map(int,c); i=i.crop((x,y,x+cw,y+ch))
    ims.append(i.resize((w,i.height*w//i.width)))
n=min(len(ims),int(os.environ.get("COLS","3"))); h=max(i.height for i in ims); O=Image.new("RGB",(n*w,-(-len(ims)//n)*h))
for k,i in enumerate(ims): O.paste(i,(k%n*w,k//n*h))
O.save(o,quality=82); print(o,O.size)

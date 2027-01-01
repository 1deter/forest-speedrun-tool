"""crop.py out.jpg cols w [l,t,r,b] pics...: small crops side by side"""
import sys
from PIL import Image
out,cols,w=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]); box=[float(v) for v in sys.argv[4].split(",")]; ps=sys.argv[5:]
im=[]
for p in ps:
    i=Image.open(p).convert("RGB"); W,H=i.size; i=i.crop((int(box[0]*W),int(box[1]*H),int(box[2]*W),int(box[3]*H))); im.append(i.resize((w,int(i.height*w/i.width)),Image.LANCZOS))
h=max(i.height for i in im); rows=(len(im)+cols-1)//cols; s=Image.new("RGB",(cols*(w+6),rows*(h+6)),"white")
for n,i in enumerate(im): s.paste(i,((n%cols)*(w+6),(n//cols)*(h+6)))
s.save(out,quality=82); print(out,s.size)

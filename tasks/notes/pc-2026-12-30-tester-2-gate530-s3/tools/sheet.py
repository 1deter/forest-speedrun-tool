import sys,os
from PIL import Image,ImageDraw
def pairs(names,out,box=None,S="C:/ForestCopies/t2-530/",cols=2,w=620):
    h=0; t=[]
    for n in names:
        for k in ("live-","rep-"):
            p=S+"pics/"+k+n+".png"
            if not os.path.exists(p): im=Image.new("RGB",(1920,1080))
            else: im=Image.open(p).convert("RGB")
            if box: W,H=im.size; im=im.crop((int(box[0]*W),int(box[1]*H),int(box[2]*W),int(box[3]*H)))
            im=im.resize((w,int(im.height*w/im.width))); ImageDraw.Draw(im).text((5,4),k+n,fill="red"); t.append(im); h=im.height
    c=cols*2; s=Image.new("RGB",(w*c,h*-(-len(t)//c)))
    for i,m in enumerate(t): s.paste(m,(i%c*w,i//c*h))
    s.save(S+out,quality=85)

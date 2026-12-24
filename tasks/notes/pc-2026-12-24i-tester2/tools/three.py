import sys
from PIL import Image,ImageDraw
def rows(out,rs,w=480):
    h=w*9//16; o=Image.new("RGB",(w*max(len(r) for r in rs),h*len(rs))); d=ImageDraw.Draw(o)
    for j,r in enumerate(rs):
        for i,k in enumerate(r):
            o.paste(Image.open("C:/ForestCopies/t61/burn/%s.png"%k).convert("RGB").resize((w,h)),(i*w,j*h)); d.text((i*w+5,j*h+h-14),k,fill="red")
    o.save("C:/ForestCopies/t61/"+out,quality=78)

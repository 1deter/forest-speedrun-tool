"""sheet2: grid(names, out, cols, w): shots side by side with their names"""
from PIL import Image,ImageDraw
SHD=r"C:/Users/user/AppData/Local/Temp/claude/s/330516723209/scratchpad/t/shots/"
def grid(ns,out,cols=2,w=950,crop=None):
    I=[]
    for n in ns:
        m=Image.open(SHD+n+".jpg"); m=m.crop(crop) if crop else m; m=m.resize((w,m.height*w//m.width)); ImageDraw.Draw(m).text((w-120,3),n,fill="cyan"); I.append(m)
    h=max(m.height for m in I); o=Image.new("RGB",(w*cols,h*-(-len(I)//cols)))
    for i,m in enumerate(I): o.paste(m,(i%cols*w,i//cols*h))
    o.save(SHD+out+".jpg",quality=88)

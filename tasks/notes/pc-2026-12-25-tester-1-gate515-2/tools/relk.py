from rel import *
from PIL import ImageChops
si.main(['hover','0.05','1700','600']); time.sleep(.3)
def run(d):
    out=[]; 
    for i in range(40):
        im=grab(None).crop((90,245,1500,975))
        if out and ImageChops.difference(im,out[-1]).getbbox() is None: break
        out.append(im); si.main(['wheel','0.02','1',str(d),'0.01']); time.sleep(.25)
    return out
dn=run(-120); up=run(120); print('down',len(dn)-1,'steps; up',len(up)-1)
same=[i for i,(a,b) in enumerate(zip(dn,reversed(up))) if sum(1 for p in ImageChops.difference(a,b).convert('L').histogram()[40:] if p)>0]; print('back differs at',same)
for i,im in enumerate(dn): im.save('shots/rk%02d.png'%i)
w=560; h=int(730*w/1410)
for part in range(0,len(dn),9):
    s=Image.new('RGB',(w*3,h*3)) if 0 else None
from PIL import Image,ImageDraw
for k,part in enumerate(range(0,len(dn),9)):
    s=Image.new('RGB',(w*3,(h+4)*3),(90,0,0)); d=ImageDraw.Draw(s)
    for j,im in enumerate(dn[part:part+9]): s.paste(im.resize((w,h)),((j%3)*w,(j//3)*(h+4))); d.text(((j%3)*w+w-30,(j//3)*(h+4)+4),str(part+j),fill=(255,255,0))
    s.save('shots/rks%d.jpg'%k,quality=88)

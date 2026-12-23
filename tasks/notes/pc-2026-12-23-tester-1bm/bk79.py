"""the book: shots of the replay in the first 0.2 s of each opening/closing beside the live frames"""
from wn import *
from PIL import Image,ImageDraw
def live(d,t):
    F=os.listdir("../fr/"+d); f=min(F,key=lambda f:abs(float(f[:-4])-t)); return "../fr/%s/%s"%(d,f),float(f[:-4])
TS=[2.38,2.45,2.5,2.6,5.19,5.25,5.35,7.4,7.9,8.0,8.1,19.3,19.4,19.5]
p=won("zzbka"); R(["call %s.SetView FirstPerson"%PR]); key("39"); w=300; h=169; c=7; s=Image.new("RGB",(c*(w+4),-(-len(TS)//c)*(2*h+6)),(90,0,90))
for i,t in enumerate(TS):
    f,lt=live("bk",t); at(lt); S("bkz",w=960,wait=.02)
    for k,im in enumerate((Image.open(f),Image.open("../shots/bkz.jpg"))): im=im.resize((w,h)); ImageDraw.Draw(im).text((3,3),"%s %.2f"%("LR"[k],lt),fill=(255,0,0)); s.paste(im,(i%c*(w+4),i//c*(2*h+6)+k*h))
s.save("../shots/bk79.jpg",quality=86); print("\n".join(x[:200] for x in log(p,"xception|rror|not found|page"))); key(ESC)

from recl import *
from PIL import ImageDraw
import json
def pair(a,b,ts,out,c=4,w=326,crop=None):
    h=w*9//16; s=Image.new("RGB",(c*(w+4),-(-len(ts)//c)*(2*h+6)),(90,0,90))
    for i,t in enumerate(ts):
        for k,d in enumerate((a,b)):
            F=os.listdir("../fr/"+d); f=min(F,key=lambda f:abs(float(f[:-4])-t)); im=Image.open("../fr/%s/%s"%(d,f)); im=(im.crop(crop) if crop else im).resize((w,h)); ImageDraw.Draw(im).text((3,3),d+" "+f[:-4],fill=(255,0,0)); s.paste(im,(i%c*(w+4),i//c*(2*h+6)+k*h))
    s.save("../shots/%s.jpg"%out,quality=86)
def play(spot,view,tag,t0,t1,rate=1):
    if G(PR+"._camOn")!="True": won(spot)
    R(["call %s.SetView %s"%(PR,view),"set %s.Paused true"%CK,"call %s.Seek %.3f"%(CK,t0-float(G(CK+".T"))),"wait .4","set %s.Paused false"%CK]); g=Grab(); time.sleep(.4); v,t=clk(); time.sleep(max(0,(t1-v)/rate)); v2,t2=clk(); g.end(tag,t-v)
    print(tag,"clock",round(v,2),round(v2,2),"rate %.3f"%((v2-v)/(t2-t)))
if __name__=="__main__":
    p=won("zzb1"); play("zzb1","FirstPerson","bkw",.5,21.5)
    print("\n".join(x[:230] for x in log(p,"Replay|xception|rror")))
    pair("bk","bkw",[1.7,1.85,2.0,2.15,2.3,2.5,3.3,4.2,5.25,5.5,5.8,6.1,6.75,7.4,8.0,8.4],"bkp1"); pair("bk","bkw",[9.8,10.3,10.9,11.6,11.8,12.5,13.8,14.4,16.0,16.5,17.0,18.5,19.4,19.7,20,20.4],"bkp2")

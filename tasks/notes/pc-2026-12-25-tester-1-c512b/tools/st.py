"""st.py <tag> steps (rel.py's) -> one sheet of the pictures, 900 wide; log lines"""
import sys
from film import *
from h import _mine
def go(tag,steps,w=900,crop=None):
    p=os.path.getsize(q.LOG); N=[]
    for a in steps:
        c,_,v=a.partition(":")
        if c=="c": click(*[int(x) for x in v.split(",")])
        elif c=="h": front(); I.point_at(*[int(x) for x in v.split(",")]); time.sleep(.3)
        elif c=="k": x=v.split(","); key(x[0],float(x[1]) if len(x)>1 else .05)
        elif c=="w": time.sleep(float(v))
        elif c=="g": N.append(grab(tag+v))
        elif c=="d": x=[int(y) for y in v.split(",")]; front(); I.point_at(x[0],x[1]); time.sleep(.2); safe(); I.mouse(0,0,0,2); time.sleep(.15); [ (I.point_at(x[0]+(x[2]-x[0])*k//10,x[1]+(x[3]-x[1])*k//10),time.sleep(.04)) for k in range(1,11)]; time.sleep(.2); I.mouse(0,0,0,4); time.sleep(.3)
    if N:
        A=[Image.open(os.path.join(SH,n+"_f.png")).convert("RGB") for n in N]
        if crop: A=[x.crop(crop) for x in A]
        A=[x.resize((w,x.height*w//x.width)) for x in A]; o=Image.new("RGB",(w,sum(x.height+4 for x in A))); y=0
        for x in A: o.paste(x,(0,y)); y+=x.height+4
        o.save(os.path.join(SH,tag+"_s.jpg"),quality=85)
    print("\n".join(x[:220] for x in log(p,"Run mode|Runs tab|xception|rror|Notice|HUD|Splits|split")[-14:]))
if __name__=="__main__": go(sys.argv[1],sys.argv[2:])

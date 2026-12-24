"""g2.py steps: c:x,y click at full px | h:x,y pointer there | k:sc | w:s | g:name ; sheet of the pictures; log lines since"""
from rel import *
import sys
def run(a,w=1100,crop=None,out="sheet"):
    p=os.path.getsize(q.LOG); N=[]
    for s in a:
        c,_,v=s.partition(":")
        if c=="c": click(*[int(x) for x in v.split(",")]); time.sleep(.25)
        elif c=="h": front(); I.point_at(*[int(x) for x in v.split(",")]); time.sleep(.35)
        elif c=="k": key(v)
        elif c=="w": time.sleep(float(v))
        elif c=="g": time.sleep(.15); grab(v); N.append(v)
    ims=[Image.open(os.path.join(SH,n+"_f.png")).convert("RGB") for n in N]
    if crop: ims=[i.crop(crop) for i in ims]
    ims=[i.resize((w,i.height*w//i.width)) if i.width>w else i for i in ims]
    if ims:
        o=Image.new("RGB",(max(i.width for i in ims),sum(i.height+6 for i in ims)),(200,0,0)); y=0
        for i in ims: o.paste(i,(0,y)); y+=i.height+6
        o.save(os.path.join(SH,out+".jpg"),quality=88)
    print("\n".join(x[:200] for x in log(p,".")[-14:]))
if __name__=="__main__":
    A=sys.argv[1:]; crop=None; out="sheet"
    if A[0].startswith("crop="): crop=[int(x) for x in A.pop(0)[5:].split(",")]
    if A[0].startswith("out="): out=A.pop(0)[4:]
    run(A,crop=crop,out=out)

"""rel.py <tag> <steps...>: real input and window grabs, no bridge. c:x,y  k:sc[,hold]  w:sec  g:name  f (left click where the pointer is held)  mv:n,dx,dy"""
import sys,time,os
from h import *
from h import _mine
from PIL import ImageGrab
def grab(n,w=900):
    front(); time.sleep(.1); i=_mine(); im=ImageGrab.grab(i[2:6],all_screens=True); im.convert('RGB').save(os.path.join(SH,n+'_f.png')); im=im.resize((w,im.height*w//im.width)); im.convert("RGB").save(os.path.join(SH,n+".jpg"),quality=85); return n
if __name__=="__main__":
    tag=sys.argv[1]; N=[]; p=os.path.getsize(q.LOG)
    for a in sys.argv[2:]:
        c,_,v=a.partition(":")
        if c=="c": click(*[int(x) for x in v.split(",")])
        elif c=="k": x=v.split(","); key(x[0],float(x[1]) if len(x)>1 else .05)
        elif c=="w": time.sleep(float(v))
        elif c=="g": N.append(grab(tag+v))
        elif c=="f": fire()
        elif c=="mv": move(*[int(x) for x in v.split(",")])
        elif c=="t": typ(v)
        elif c=="wh": [ (front(),centre(),I.mouse(0,0,int(v.split(",")[1]),0x800),time.sleep(.1)) for _ in range(int(v.split(",")[0]))]
    A=[Image.open(os.path.join(SH,n+".jpg")) for n in N]; hh=max(a.height for a in A) if A else 1; o=Image.new("RGB",(900,(hh+4)*max(1,len(A)))); [o.paste(a,(0,k*(hh+4))) for k,a in enumerate(A)]; o.save(os.path.join(SH,tag+"_all.jpg"),quality=85)
    print("\n".join(x[:200] for x in log(p,"rror|xception|Run |Replay:|restart|Restart|finished|loaded|Savestate")[-25:]))

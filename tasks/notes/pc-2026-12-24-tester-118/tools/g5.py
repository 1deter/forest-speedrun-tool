from g1 import *
from PIL import Image,ImageDraw
SP="e2e-seamT"; FO=os.path.dirname(q.DIR)
def shp(n,box=None,w=640,pre=()): S(n,box,w=w,wait=.25,pre=pre)
def sheet(names,out,c=3,w=520):
    A=[Image.open(SH+"/%s.jpg"%n) for n in names]; h=w*A[0].height//A[0].width; o=Image.new("RGB",(w*c,h*((len(A)+c-1)//c)))
    for i,(a,n) in enumerate(zip(A,names)): o.paste(a.resize((w,h)),((i%c)*w,(i//c)*h)); ImageDraw.Draw(o).text(((i%c)*w+6,(i//c)*h+18),n,fill=(255,60,60))
    o.save(SH+"/%s.jpg"%out,quality=85); print("sheet",out)
def wopen(view="FirstPerson"):
    R(["tab close","call %s.ToggleReplayCamera"%PM])
    for _ in range(25):
        if on(): break
        time.sleep(.2)
    if not on(): raise SystemExit("no WATCH")
    R(["set %s._camView %s"%(PM,view)]); seek(.8,True); R(["wait .8"])

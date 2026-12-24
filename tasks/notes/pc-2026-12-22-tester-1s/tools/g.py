"""g.py steps...: release build (no bridge), real input, desktop grabs. x,y click (960-wide) | key:SC[:hold] | w:s | until:<log regex>:<max s> | s:name[:width[:l,t,r,b]] grab"""
from h import *
from h import _mine
from PIL import ImageGrab
def rect(): i=_mine(); return i[2:6]
def grab(n,w=960,crop=None):
    front(); im=ImageGrab.grab(rect(),all_screens=True); full=im.size
    if crop: im=im.crop(crop)
    if w and im.width>w: im=im.resize((w,im.height*w//im.width))
    im.save(os.path.join(SH,n+(".png" if not w else ".jpg"))); print("shot",n,full)
P0=os.path.getsize(q.LOG)
if __name__=="__main__":
  front(); time.sleep(.3)
  for a in sys.argv[1:]:
    if a.startswith("w:"): time.sleep(float(a[2:]))
    elif a.startswith("key:"): k=a.split(":"); key(k[1],float(k[2]) if len(k)>2 else .05)
    elif a.startswith("until:"):
        _,r,m=a.split(":"); t=time.time()
        while time.time()-t<float(m) and not log(P0,r): time.sleep(.3)
        print("until",r,"%.1f s"%(time.time()-t),log(P0,r)[-1:])
    elif a.startswith("s:"):
        k=a.split(":"); grab(k[1],int(k[2]) if len(k)>2 else 960,tuple(int(v) for v in k[3].split(",")) if len(k)>3 else None)
    else: x,y=[float(v) for v in a.split(",")]; r=rect(); k=(r[2]-r[0])/960.; click(x*k,y*k)

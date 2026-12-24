"""fallx.py: zz fall, R, a picture each half second (whole + timer), log lines with their time after R"""
import time
from h import *; import gs
from PIL import ImageGrab,ImageDraw
p=os.path.getsize(q.LOG); key("13"); t=time.time(); F=[]; seen={}
import h as _h; front(); w=_h._mine()
while time.time()-t<11:
    F.append((time.time()-t,ImageGrab.grab((w[2],w[3],w[4],w[5]),all_screens=True)))
    for l in log(p,"Run '|Death|death|rror|xception"): seen.setdefault(l,round(time.time()-t,2))
    time.sleep(.35)
W_,H_=400,325; o=Image.new("RGB",(W_*7,H_*((len(F)+6)//7)))
for i,(a,m) in enumerate(F):
    c=m.crop((1500,20,1920,125)).resize((400,100)); b=m.resize((400,225)); x,y=i%7*W_,i//7*H_; o.paste(b,(x,y)); o.paste(c,(x,y+225)); ImageDraw.Draw(o).text((x+4,y+30),"%.1f s"%a,fill="magenta")
o.save(SH+"/fall.jpg",quality=88); print(len(F),o.size); [print(v,k[:200]) for k,v in seen.items()]
F[-1][1].save(SH+"/fall_end.png")

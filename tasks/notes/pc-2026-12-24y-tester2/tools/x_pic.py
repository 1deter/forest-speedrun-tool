"""x_pic.py: pic(tag,key): world frozen, the switch on / off / on, three pictures and what differs"""
from ob import *
from PIL import Image,ImageChops,ImageDraw
import numpy as np
O2=Path(D+"shots/t816"); O2.mkdir(exist_ok=True)
PM=None
def perf():
    global PM
    if PM is None:
        PM="OverlayPlugin._host._modules[gamefixes]._perf" if not os.environ.get("PM") else os.environ["PM"]
    return PM
def idx(key):
    for i in range(45):
        b=R("get %s %s._fixes[%d].Key"%(P,perf(),i))[0]
        if b.lines and '"%s"'%key in b.lines[0]: return i
    raise SystemExit("no switch "+key)
def applied(i): return str(G.get(P,perf()+"._fixes[%d].Applied"%i))=="True"
def setsw(i,on):
    if applied(i)!=on: R("call %s %s.Toggle %d"%(P,perf(),i))
    assert applied(i)==on
def pic(tag,key,i=None):
    i=idx(key) if i is None else i
    R("set static:UnityEngine.Time timeScale 0"); time.sleep(.4); n=[]
    for k,on in (("on1",True),("off",False),("on2",True)):
        setsw(i,on); time.sleep(.5); q="%s_%s"%(tag,k); R("shot "+q); time.sleep(.2); n.append(q)
    shots(O2,n); im=[Image.open(O2/(q+".png")).convert("RGB") for q in n]; a=[np.asarray(x).astype(int) for x in im]
    for q_ in a: q_[790:1060,1610:1880]=0; q_[960:1020,40:620]=0; q_[:40,:460]=0   # the dial pulses in real time; our text
    def d(x,y):
        v=np.abs(x-y).max(2); return "mean %.3f max %d over10 %.3f%%"%(v.mean(),v.max(),100*(v>10).mean())
    print(tag,"| on/on:",d(a[0],a[2]),"| on/off:",d(a[0],a[1]),flush=True)
    w=np.clip(np.abs(a[0]-a[1])*8,0,255).astype("uint8"); S=Image.new("RGB",(1920,1080))
    for j,x in enumerate((im[0],im[1],Image.fromarray(w),Image.fromarray(np.clip(np.abs(a[0]-a[2])*8,0,255).astype("uint8")))): S.paste(x.resize((960,540),Image.LANCZOS),(j%2*960,j//2*540))
    dr=ImageDraw.Draw(S)
    for j,s_ in enumerate(("ON","OFF","ON-OFF x8","ON-ON x8")): dr.text((j%2*960+8,j//2*540+70),tag+" "+s_,fill="yellow")
    S.save(O2/(tag+".jpg"),quality=88); return i
def thaw(): R("set static:UnityEngine.Time timeScale 1")

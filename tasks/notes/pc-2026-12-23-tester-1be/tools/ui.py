"""ui.py <tag> steps: c:x,y (1300-wide coords) t:text k:scan w:sec b:bridge h:a+b ; a shot after every step but w; one sheet <tag>_all"""
from rp import *
tag=sys.argv[1]; p=os.path.getsize(q.LOG); n=[]; 
def shot(l):
    m="%s%d"%(tag,len(n)); S(m,w=1300,wait=.05); n.append((m,l))
for a in sys.argv[2:]:
    k,v=a.split(":",1)
    if k=="c": c2(*map(float,v.split(",")))
    elif k=="t": typ(v)
    elif k=="k": key(v)
    elif k=="h": hot(*v.split("+"))
    elif k=="b": print(R([v])[-400:])
    elif k=="w": time.sleep(float(v)); continue
    elif k=="s": pass
    time.sleep(.45); shot(a)
ims=[Image.open(os.path.join(SH,m+".jpg")) for m,_ in n]; W2=1000 if len(ims)<3 else 860
if len(ims)>1:
    c=2; w=W2; h=ims[0].height*w//ims[0].width; r=(len(ims)+1)//2; o=Image.new("RGB",(w*c,h*r))
    for i,im in enumerate(ims): o.paste(im.resize((w,h)),((i%c)*w,(i//c)*h))
    o.save(os.path.join(SH,tag+"_all.jpg"),quality=85)
print("\n".join(x[:260] for x in log(p,"pload|ebsite|xception|\\[Error|Site|spot|Spot|nline|egment")))

"""live over replay, the tab strip, at run times: pair.py out t0 t1 step"""
import sys,os,json,time,statistics
from PIL import Image,ImageDraw
S="C:/ForestCopies/t106/h/"; at=json.load(open(S+"book.json"))["at"]
def frames(d):
    o=[]
    for f in sorted(os.listdir(S+"film/"+d)):
        if f.endswith(".jpg"):
            p=S+"film/"+d+"/"+f; o.append((time.mktime(time.strptime("20261230"+f[:6],"%Y%m%d%H%M%S"))+int(f[7:10])/1000,p))
    return o
lo=min(os.path.getmtime(S+"pics/live-%s.png"%n)-v["t"] for n,v in at.items())-0.4; ro=statistics.median(json.load(open(S+"bkrep.json")))
A,B=frames("bklive"),frames("bkrep"); a,b,st=map(float,sys.argv[2:5]); near=lambda F,t:min(F,key=lambda q:abs(q[0]-t))
rows=[]; t=a
while t<=b: rows.append(t); t+=st
W=560; box=(300,90,900,300); im=Image.new("RGB",(4*W,196*-(-len(rows)//2)))
for i,t in enumerate(rows):
    for k,(F,o) in enumerate(((A,lo),(B,ro))):
        q=near(F,o+t); c=Image.open(q[1]).crop(box).resize((W-4,194)); ImageDraw.Draw(c).text((4,2),"%s %.2f (%+.2f)"%(("live","replay")[k],t,q[0]-o-t),fill="red"); im.paste(c,((i%2*2+k)*W,i//2*196))
im.save(S+sys.argv[1],quality=85); print(len(A),len(B),round(1/((A[-1][0]-A[0][0])/len(A)),1))

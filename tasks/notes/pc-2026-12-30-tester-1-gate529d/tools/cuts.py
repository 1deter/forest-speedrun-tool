import os,sys
from PIL import Image,ImageDraw,ImageChops,ImageStat
S="C:/ForestCopies/t106/h/"; d=S+"film/starts/"; F=sorted(f for f in os.listdir(d) if f.endswith(".jpg"))
def sm(f): q=Image.open(d+f); q.draft("L",(320,180)); return q.convert("L").resize((96,54))
P=[sm(f) for f in F]; D=[0]+[ImageStat.Stat(ImageChops.difference(a,b)).mean[0] for a,b in zip(P,P[1:])]
c=[i for i,v in enumerate(D) if v>12]; g=[]
for i in c:
    if not g or i-g[-1][-1]>4: g.append([i])
    else: g[-1].append(i)
print(len(F),[(q[0],round(max(D[i] for i in q),1)) for q in g])
w=220; h=124; im=Image.new("RGB",(w*10,h*len(g)))
for y,q in enumerate(g):
    for k,i in enumerate(range(q[0]-1,q[0]+9)):
        if i<len(F): z=Image.open(d+F[i]).resize((w-2,h-2)); ImageDraw.Draw(z).text((2,0),"%d %s"%(i,F[i][4:10]),fill="red"); im.paste(z,(k*w,y*h))
im.save(S+"cuts.jpg",quality=82)

import b,sys
from PIL import Image,ImageDraw
n=sys.argv[1]; P="call static:RD"+n; B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
F=[l.split() for l in open("../out/th1_live.txt") if l[:2]=="#f"]
tps=[(float(b_[1]),b_[3:]) for a,b_ in zip(F,F[1:]) if abs(float(a[3])-float(b_[3]))+abs(float(a[5])-float(b_[5]))>1.2]
t4=[t for t,p in tps if t>5][-5:-1]; T=[5.92,9.93,13.95,17.97]; print(tps,T)
S={}
for l in open("../out/th1_live.txt"):
    w=l.split()
    if w[1] in("-659690","-658318") and l[0]!="#":
        if S.get(w[1])!=w[-1]: print(w[0],w[1],w[3:6],"state",w[-1]); S[w[1]]=w[-1]
L=[P+"Rep Watch C:/ForestCopies/t27/runs/th1.run none","wait 1.5"]
for i,t in enumerate(T): L+=[P+"Rep At %.3f FirstPerson 100"%t,"wait 0.3","shot u%d"%i]
b.run("\n".join(L+[P+"Rep Stop"]),60)
o=Image.new("RGB",(4*480,540))
for j,p in enumerate("tu"):
    for i in range(4):
        m=Image.open(B+"\\%s%d.png"%(p,i)).convert("RGB").resize((480,270)); ImageDraw.Draw(m).text((200,5),("live" if p=="t" else "WATCH %.2f"%T[i]),fill="red"); o.paste(m,(i*480,j*270))
o.save("../out/thr.jpg",quality=88)

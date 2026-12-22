"""fall.py <n> <kind>: a run in which one enemy is killed before a fixed camera, then WATCH from the same camera at the same run times"""
import b,sys,glob,re,shutil
from PIL import Image,ImageDraw
n,kind=sys.argv[1:3]; P="call static:RD"+n; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"; S="s-16a000000001"; B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
old=set(glob.glob(R+r"\**\*.run",recursive=True)); W=[.1,.4,.4,.5,.8,1.2]
L=["set static:Cheats NoEnemies false","restart "+S,"wait 2","tp 648 95.3 -685 0","wait 0.3",P+"Tr WakeAll 75","wait 2.5",P+"Fx On %s 5 1.5"%kind,"wait 0.2",P+"Tr Info","shot f0",P+"Fx Kill "+kind]
for i,w in enumerate(W): L+=["wait %.1f"%w,P+"Tr Info","shot f%d"%(i+1)]
L+=[P+"Fx Off","tp 650 97 -620 180","wait 1.8"]
bl=b.run("\n".join(L),60); t=[]
for c,r in bl:
    x=" ".join(r); m=re.search(r"elapsed ([\d.]+)",x)
    if m and "Info" in c: t.append(float(m[1]))
    if " Fx" in c or "Fx " in c: print(c[-20:],x[:160])
f=sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old)[-1]; shutil.copy(f,r"C:\ForestCopies\t21\runs\fall_%s.run"%kind); print(f,t)
L=["set static:Cheats NoEnemies true",P+"Rep Watch C:/ForestCopies/t21/runs/fall_%s.run %s"%(kind,S),"wait 2.5",P+"Fx At"]
for i,x in enumerate(t): L+=[P+"Rep At %.3f Chase 100"%x,"wait 0.3","shot g%d"%i]
L+=[P+"Fx Off",P+"Rep Stop","set static:Cheats NoEnemies false"]
for c,r in b.run("\n".join(L),60):
    if any("rror" in x for x in r) or "Watch" in c: print(c[-40:]," ".join(r)[:200])
o=Image.new("RGB",(7*330,2*300))
for j,p in enumerate("fg"):
    for i in range(7):
        m=Image.open(B+"\\%s%d.png"%(p,i)).convert("RGB"); w,h=m.size; m=m.crop((int(w*.2),0,int(w*.8),h)).resize((328,298)); ImageDraw.Draw(m).text((6,6),("live " if p=="f" else "WATCH ")+"%.2f"%t[i],fill=(255,40,40)); o.paste(m,(i*330,j*300))
o.save(r"C:\ForestCopies\t21\out\fall_%s.jpg"%kind,quality=85)

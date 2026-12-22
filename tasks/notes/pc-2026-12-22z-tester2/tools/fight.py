"""fight.py <n> <tag>: ~25 s among woken cannibals, the live tracks logged; then WATCH of that run, the copies' tracks logged, shots at the same run times; a sheet"""
import b,sys,glob,os,shutil,re
from PIL import Image,ImageDraw
n,tag=sys.argv[1:3]; P="call static:RD"+n; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"; S="s-16a000000001"; O="C:/ForestCopies/t23/out/"; B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
for f in (tag+"_live.txt",tag+"_copy.txt"):
    if os.path.exists(O+f): os.remove(O+f)
old=set(glob.glob(R+r"\**\*.run",recursive=True))
L=["set static:Cheats GodMode true","restart "+S,"wait 2",P+"Tr Rec "+O+tag+"_live.txt","tp 655 95.3 -688 0","wait 0.4",P+"Tr WakeAll 75"]
for i,(x,z,y) in enumerate([(655,-688,0),(655,-688,0),(648,-694,60),(640,-700,30),(646,-690,200),(652,-684,120)]): L+=["wait 3","shot l%d"%i,P+"Tr Info","tp %d 95.3 %d %d"%(x,z,y)]
L+=["wait 2.5","tp 650 97 -620 180","wait 1.5",P+"Tr Stop"]
T=[]
for c,r in b.run("\n".join(L),60):
    m=re.search(r"elapsed ([\d.]+)"," ".join(r))
    if m: T.append(float(m[1]))
f=sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old)[-1]; shutil.copy(f,O+"../runs/%s.run"%tag); print(f,os.path.getsize(f),T)
L=["restart "+S,"wait 1.5",P+"Tr Play "+O+tag+"_copy.txt",P+"Rep Watch C:/ForestCopies/t23/runs/%s.run %s"%(tag,S),"wait %.1f"%(T[-1]+4),P+"Tr Stop"]+sum([[P+"Rep At %.3f FirstPerson 100"%t,"wait 0.25","shot v%d"%i,"wait 0.1"] for i,t in enumerate(T)],[])+[P+"Rep Stop"]
for c,r in b.run("\n".join(L),75):
    if "rror" in " ".join(r): print(c,r)
o=Image.new("RGB",(len(T)*400,450))
for i in range(len(T)):
    for j,p in enumerate("lv"):
        m=Image.open(B+"\\%s%d.png"%(p,i)).convert("RGB").resize((400,225)); ImageDraw.Draw(m).text((150,5),("live " if j==0 else "WATCH ")+"%.2f"%T[i],fill="red"); o.paste(m,(i*400,j*225))
o.save(O+tag+".jpg",quality=85)

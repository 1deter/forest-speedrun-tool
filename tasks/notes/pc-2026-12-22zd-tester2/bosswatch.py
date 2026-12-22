"""bosswatch.py <n>: WATCH boss.run (no spot) from the kept cameras at the same run times; a sheet, live above WATCH"""
import b,sys,json
from PIL import Image,ImageDraw
n=sys.argv[1]; P="call static:RD"+n; t=json.load(open(r"C:\ForestCopies\t27\out\boss.json")); B=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge"
L=[P+"Tr Play C:/ForestCopies/t27/out/bo_copy0.txt",P+"Rep Watch C:/ForestCopies/t27/runs/boss.run none","wait 27",P+"Tr Stop",P+"Rep State",P+"Tr Lefts"]
for i,x in enumerate(t): L+=[P+"Rep At %.3f Chase 100"%x,"wait 0.2",P+"Fx Kept %d"%i,"wait 0.1","shot m%d"%i]
L+=[P+"Tr Lefts",P+"Fx Off",P+"Rep Stop"]
for c,r in b.run("\n".join(L),70):
    if "Watch" in c or "Lefts" in c or "State" in c or any("rror" in x for x in r): print(c[-30:]," ".join(r)[:500])
k=len(t); o=Image.new("RGB",(k*256,600))
for j,p in enumerate("nm"):
    for i in range(k):
        m=Image.open(B+"\\%s%d.png"%(p,i)).convert("RGB"); w,h=m.size; m=m.crop((int(w*.26),0,int(w*.74),h)).resize((254,298)); ImageDraw.Draw(m).text((6,20),("live " if p=="n" else "WATCH ")+"%.2f"%t[i],fill=(255,60,60)); o.paste(m,(i*256,j*300))
o.save(r"C:\ForestCopies\t27\out\boss.jpg",quality=85)

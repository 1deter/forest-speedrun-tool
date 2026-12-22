"""bossrun.py <n>: the boss fight recorded: 8 stops with a camera on her, her death, the finish; saves what was seen for bosswatch.py"""
import b,sys,glob,re,shutil,json
n=sys.argv[1]; P="call static:RD"+n; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"; old=set(glob.glob(R+r"\**\*.run",recursive=True))
L=["set static:Cheats GodMode true","restart s-20a000000001","wait 1.2",P+"Tr Bo true",P+"Tr Rec C:/ForestCopies/t27/out/bo_live.txt",P+"Sl On 1 20 3.3 40",P+"Tr Info","tp -398 -350 418 180","wait 0.5"]
def stop(i,w): return ["wait %.1f"%w,P+"Fx Boss %d 9 1.5"%i,"wait 0.05",P+"Tr Info",P+"Fx Boss %d 9 1.5"%i,"shot n%d"%i]
for i in range(6): L+=stop(i,1.6)+["tp -398 -350 %d 180"%(404 if i%2==0 else 418)]
L+=[P+"Kd Roster 90",P+"Bx Hurt 100000"]
for i in range(6,9): L+=stop(i,0.7 if i==6 else 1.5)
L+=["wait 3",P+"Tr Stop",P+"Sl Off",P+"Fx Off",P+"Kd Roster 90","tp -398 -347 446 0","wait 2",P+"Tr Info"]
t=[];sec=[]
for c,r in b.run("\n".join(L),80):
    x=" ".join(r); m=re.search(r"state (\w+) elapsed ([\d.]+)",x)
    if "Info" in c: print(m and m.groups()); sec.append(float(m[2]))
    elif "Boss" in c or "Hurt" in c or "rror" in x: print(c[-20:],x[:230])
    elif "Roster" in c: print(x[:900])
json.dump(sec[1:10],open(r"C:\ForestCopies\t27\out\boss.json","w"))
f=sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old); print(f)
if f: shutil.copy(f[-1],r"C:\ForestCopies\t27\runs\boss.run")

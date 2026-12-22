"""hopf.py <n> <tag> fight|animals|boom: ~22 s recorded with slow frames on purpose, live tracks logged; WATCH twice (even, then slow frames), copy tracks logged"""
import b,sys,glob,os,shutil,re
n,tag,k=sys.argv[1:4]; P="call static:RD"+n; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"; S="s-16a000000001"; O="C:/ForestCopies/t27/out/"
SL=P+"Sl On "+(sys.argv[4] if len(sys.argv)>4 else "1 20 3.3 40").replace(","," ")
old=set(glob.glob(R+r"\**\*.run",recursive=True))
L=["set static:Cheats GodMode true","restart "+S,"wait 2",P+"Tr An %s"%("true" if k=="animals" else "false"),P+"Tr Rec "+O+tag+"_live.txt",SL,"tp 655 95.3 -688 0","wait 0.4"]
if k=="fight":
    L+=[P+"Tr WakeAll 75",P+"Tr Relist"]
    for x,z,y in [(655,-688,0),(655,-688,0),(648,-694,60),(640,-700,30),(646,-690,200),(652,-684,120)]: L+=["wait 3","tp %d 95.3 %d %d"%(x,z,y)]
if k=="animals":
    L+=[P+"An Spawn deerGo,rabbitGo,deerGo,rabbitGo 9","wait 0.2",P+"Tr Relist","wait 1.3"]
    for x,z,y in [(657,-684,0),(652,-680,340),(660,-676,40),(650,-674,300),(655,-668,20),(648,-680,200),(658,-690,90)]: L+=["tp %d 95.6 %d %d"%(x,z,y),"wait 2.5"]
if k=="male":
    L+=[P+"Kd Spawn amount_male=3 655 -668","wait 4",P+"Tr WakeAll 75",P+"Tr Relist"]
    for x,z,y in [(655,-690,0),(648,-694,60),(640,-700,30),(652,-684,120),(665,-690,300),(655,-672,180),(645,-690,40)]: L+=["wait 2.1","tp %d 96 %d %d"%(x,z,y)]
if k=="thr":
    L+=[P+"Kd Spawn amount_male=3 655 -668","wait 4",P+"Tr WakeAll 75",P+"Tr Relist","wait 1"]
    for i in range(4): L+=[P+"Sl Boom mutant_male 14","wait 0.35","shot t%d"%i,"wait 2.6","tp %d 96 -688 %d"%(652+i*2,i*20)]
if k=="boom":
    L+=[P+"Tr WakeAll 75",P+"Tr Relist","wait 6",P+"Sl Boom mutant_male 6","wait 5",P+"Sl Boom mutant_female 6","wait 4",P+"Kd Kill 0 hit","wait 4"]
L+=["shot h_"+tag,"tp 650 97 -620 180","wait 1.2",P+"Tr Stop",P+"Sl Off",P+"Tr Info"]
for c,r in b.run("\n".join(L),75):
    if "RD" in c and not "Rec" in c or "rror" in " ".join(r): print(c.split(":")[-1][:46]," ".join(r)[:260])
f=sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old)[-1]; shutil.copy(f,O+"../runs/%s.run"%tag); print(os.path.basename(f),os.path.getsize(f)); d=float(f[:-4].rsplit("_",1)[1])
for i,sl in enumerate([[],[SL]]):
    L=["restart "+S,"waitidle 30","wait 1",P+"Tr Play "+O+tag+"_copy%d.txt"%i,P+"Bg On"]+sl+[P+"Rep Watch C:/ForestCopies/t27/runs/%s.run none"%tag,"wait %.1f"%(d+1.5),P+"Tr Stop",P+"Bg Off "+O+tag+"_start%d.txt"%i,P+"Sl Off",P+"Rep Stop"]
    for c,r in b.run("\n".join(L),75):
        if "rror" in " ".join(r) or "Watch" in c: print(c[-60:]," ".join(r)[:200])

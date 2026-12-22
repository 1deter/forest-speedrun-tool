"""killrun.py <n>: a run at the surface spot in which three enemies are killed, then its finish"""
import b,sys,glob,os
n=sys.argv[1]; P="call static:RD"+n; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"
old=set(glob.glob(R+r"\**\*.run",recursive=True))
L=["restart s-16a000000001","wait 2",P+"Tr An true",P+"Tr Rec C:/ForestCopies/t20/out/k1.txt","tp 655 95.3 -686 180","wait 0.5",P+"Tr WakeAll 75","wait 3",P+"Kd Roster 75","shot k0"]
for i in (0,2,3): L+=[P+"Kd Kill %d hit"%i,"wait 0.6","shot k%d"%(len([x for x in L if x.startswith("shot")])),"wait 2.5",P+"Kd Roster 75"]
L+=["shot k7","tp 650 97 -620 180","wait 1.5",P+"Tr Stop"]
b.show(b.run("\n".join(L),60))
for f in sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old): print(f,os.path.getsize(f))

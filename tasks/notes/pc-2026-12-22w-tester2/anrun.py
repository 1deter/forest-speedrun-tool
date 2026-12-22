"""anrun.py <n>: a run at the surface spot with animals and woken enemies, logged; the attempt is saved by a restart"""
import b,sys,glob,os
n=sys.argv[1]; P="call static:RD"+n; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"
old=set(glob.glob(R+r"\**\*.run",recursive=True))
L=["restart s-16a000000001","wait 2",P+"Tr An true",P+"Tr Rec C:/ForestCopies/t20/out/an1.txt",P+"An Spawn deerGo,rabbitGo,boarGo,raccoonGo,squirrelGo,lizardGo,tortoiseGo 10","wait 0.6",P+"An Roster 40",
"tp 655 95.3 -688 0","wait 0.4",P+"Tr Info",P+"Tr WakeAll 75","wait 4","shot a0","tp 640 95.3 -700 20","wait 5","shot a1",P+"Kd Roster 60",P+"Kd Kill 1 hit","wait 4","shot a2",P+"An KillAll","wait 3","shot a3",P+"Tr Info","tp 650 97 -620 180","wait 1.5",P+"Tr Stop"]
b.show(b.run("\n".join(L),75))
for f in sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old): print(f,os.path.getsize(f))

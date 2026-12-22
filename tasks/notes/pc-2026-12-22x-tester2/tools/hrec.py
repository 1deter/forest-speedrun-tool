"""hrec.py <n> cave|surf : records a run with the enemies near it; prints the new .run and copies it to runs/h<kind>.run"""
import b,sys,glob,os,shutil,time
n,k=sys.argv[1:3]; P="call static:RD"+n; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"
old=set(glob.glob(R+r"\**\*.run",recursive=True)); S={"cave":"s-17a000000002","surf":"s-16a000000001"}[k]
L=["set static:Cheats GodMode true","restart "+S,"wait 3",P+"Tr Info","player"]
if k=="cave": L+=["tp 1285.5 -70 608 90","wait 3","tp 1288 -69.5 609 60","wait 4","shot r0","tp 1284 -70 608 90","wait 4","shot r1",P+"Tr Info","tp 1281.83 -20 607.93 90"]
else: L+=["tp 655 95.3 -688 0","wait 0.5",P+"Tr WakeAll 75","wait 5","shot r0","tp 640 95.3 -700 20","wait 5","shot r1",P+"Tr Info","tp 650 97 -620 180"]
L+=["wait 2",P+"Tr Info"]
b.show(b.run("\n".join(L),90)); time.sleep(1.5)
for f in sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old): print(f,os.path.getsize(f)); shutil.copy(f,r"C:\ForestCopies\t21\runs\h%s.run"%k)

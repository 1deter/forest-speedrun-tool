"""white.py: a wall blueprint placed in a short run; WATCH of it: how the blueprint looks"""
import b,glob,os,sys
P="call static:RD"+open("n.txt").read().strip(); S="s-16a000000001"; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"+"\\"+S
b.run("\n".join(["restart "+S,"waitidle 20","wait 1.5","tp 650 95.3 -684 270 25","wait .5",P+"Bu Make WallEx","wait .8","press Fire1","wait .4","tp 650 95.3 -684 300 25","wait .7","press Build","wait 1.5","shot p0","wait 1","tp 650 97 -620 180","wait 1.5"]),60)
f=max(glob.glob(R+r"\2*.run*"),key=os.path.getmtime).replace("\\","/")
for c,r in b.run("\n".join(["restart "+S,"waitidle 20","wait 1",P+"Rep Watch %s %s"%(f,S),"wait 2.5",P+"Rep At 4.2 FirstPerson 100","wait .5","shot p1","wait .2",P+"Rep Stop"]),60):
    if "Watch" in c: print(f[-30:],r[0][:120])

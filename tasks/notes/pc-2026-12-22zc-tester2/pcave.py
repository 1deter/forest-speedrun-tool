"""pcave.py <n>: a run from the surface spot into the panel's cave (loaded during the run), the panel broken, back out, finished; runs/pcave.run"""
import b,sys,glob,os,shutil
n=sys.argv[1]; P="call static:RD"+n; R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs"; old=set(glob.glob(R+r"\**\*.run",recursive=True)); G="call player GameObject.SendMessage "
b.show(b.run("\n".join(["set static:Cheats GodMode true","restart s-16a000000001","waitidle 30","wait 1",P+"Pan Find 39.47 82.01 668.9","tp 650 95.3 -688 0","wait 1",G+"InACave","tp 37.2 82.6 671.2 142","wait 4",P+"Pan Find 39.47 82.01 668.9",P+"Pan Desc",P+"Pan Lamp 37 84 671 1.5","shot pc0",P+"Pan Break","wait 1","shot pc1",P+"Tr Info",G+"NotInACave","tp 650 97 -640 180","wait 1.5","tp 650 97 -620 180","wait 1.5",P+"Tr Info","player",P+"Pan Lamp 0 0 0 0"]),60))
f=sorted(set(glob.glob(R+r"\**\*.run",recursive=True))-old); print(f)
if f: shutil.copy(f[-1],"../runs/pcave.run"); print([l[:90] for l in open(f[-1],encoding="utf-8-sig") if l.startswith("w|")])

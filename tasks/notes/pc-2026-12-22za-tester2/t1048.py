"""t1048.py: a new best at t16 surf by teleport; the file, the list, the reference and WATCH right after the finish, no new start"""
import b,glob,os,time,re
R=r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\runs\s-16a000000001"; LOG=r"C:\ForestCopies\2\BepInEx\LogOutput.log"
P="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
ref=["get %s._timer.ReferenceAttempt.Duration"%P,"get %s._timer.Attempts.Count"%P,"get %s._timer.Status"%P]
old=set(glob.glob(R+r"\*.run")); pos=os.path.getsize(LOG); print("best before",min(old,key=lambda f:float(f[:-4].rsplit("_",1)[1])).split("\\")[-1])
b.show(b.run("\n".join(["restart s-16a000000001","waitidle 30","wait 1.5"]+ref+["tp 648 95.3 -685 0","wait 2.5","tp 650 97 -620 180","wait 0.1"]+ref+["shot n0"]),60))
new=[f for f in glob.glob(R+r"\*.run") if f not in old]; print("new files",[(os.path.basename(f),time.strftime("%H:%M:%S",time.localtime(os.path.getmtime(f)))) for f in new],"now",time.strftime("%H:%M:%S"))
for l in open(LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"Run '.*(finished|started)|NEW BEST",l): print(l[:230])
b.show(b.run("\n".join(["tab Practice","select s-16a000000001","wait 2","shot n1","call %s.ToggleReplayCamera"%P,"wait 1.5","shot n2","get %s._camOn"%P,"call %s.ToggleReplayCamera"%P,"wait 1"]+ref),60))

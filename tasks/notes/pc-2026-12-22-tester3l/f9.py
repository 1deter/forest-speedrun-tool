"""f9.py <spot> <tag> plain|esc|auto [bridge lines ;;]: a run finished, a real F9 on the finish screen (esc = with the ESC menu open), shots before and after, then a real ESC ends the replay"""
import b,quick,sys,os,re,time
from key import key
s,tag,m=sys.argv[1:4]; mid=sys.argv[4].split(";;") if len(sys.argv)>4 else ["axis Vertical 1 0.6","wait 3","tp 650 96 -664 0"]
P="call static:RD535"; M="get BepInEx_Manager OverlayPlugin._host._modules[practicerun]."
Q=[M+"_camOn",M+"_clock.T","get static:TheForest.Utils.LocalPlayer IsInCaves","get static:TheForest.Utils.LocalPlayer Inventory.CurrentView","get static:UnityEngine.Time timeScale"]
def go(L,t=60):
    for c,r in b.run("\n".join(L),t):
        if c.startswith("get") or "rror" in " ".join(r): print("  ",c[-34:],"|"," ".join(r)[-90:])
pos=os.path.getsize(quick.LOG)
go(["set static:Cheats GodMode true","select "+s,"restart "+s,"waitidle 40","wait 2.5"]+mid+["wait 0.8" if m=="auto" else "wait 1.5","shot %s0"%tag])
if m=="esc": go(["press Esc 3","wait 1.2","shot %s1"%tag]+Q[3:])
print("F9",key("43")); time.sleep(.6); go(["shot %s2"%tag,"wait 2.5"]+Q+["shot %s3"%tag])
print("ESC",key("01")); time.sleep(1); go(Q+["shot %s4"%tag])
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"finished in|Recording:|WATCH|xception|\[Error|\[Warn|eplay camera|menu",l) and "Bridge #" not in l: print("LOG",l[:210])

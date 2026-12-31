# step 10: the teammate's copy starts with the practice file and joins the host's lobby
from lib import *
import shutil
C.close([j],C.G.game_pids,print)
p=j.root+r"\BepInEx\plugins\ForestOverlay.Practice.dll"
if sys.argv[1]=="practice": shutil.copyfile(WT+r"\bin\Dev\net35\ForestOverlay.Practice.dll",p)
elif os.path.exists(p): os.remove(p)
print("practice file in copy 3:",os.path.exists(p))
if not C.at_title(h):
    h.do("call static:UnityEngine.Application LoadLevel TitleScene"); C.until("host at the title",40,lambda:C.at_title(h)); time.sleep(3)
marks("s10"); h.do("newrun coop-try Normal"); n=R.create(C,h,"HOST GAME")
def launch(args,root): R.set_up(root); return C.launch_outside(args,root)
print("settings fit:",C.G.unfit_settings(j.root) or "yes"); C.start(j,["+connect_lobby",n],launch,print,C.answers)
C.until("the invitation",60,lambda:C.INVITED in j.log_since(0))
if len(sys.argv)>2: print("user folder of copy 3 now:", j.run("call static:TheForest.Utils.SaveSlotUtils SetUserId 0","call static:TheForest.Utils.SaveSlotUtils GetUserPath")[1][0][0])
j.do("wait 1","call %s AutoJoinAfterMPInvite.OnClientNewGame"%C.TITLE)
C.until("in the lobby",60,lambda:j.get("static:CoopLobby","IsInLobby")=="True"); time.sleep(4); pic("s10-lobby-"+sys.argv[1]); say(j,0,"Co-op run|Run mode|ractice file|practice pack",12)

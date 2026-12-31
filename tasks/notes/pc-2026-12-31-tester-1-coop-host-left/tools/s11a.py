# step 11, part 1: copy 3 without the practice file, its saves folder of this start = folder 0; joins as NEW, saves its character by the game's own JustSave
from lib import *
U="static:TheForest.Utils.SaveSlotUtils"
def folder0():
    r=j.run("call %s SetUserId 0"%U,"call %s GetUserPath"%U,"call static:CoopSteamCloud ShouldUseCloud"); print([re.sub(r"\d{8,}","<id>",l) for x in r for l in x[0]],[x[1] for x in r])
    assert "TheForest/0/" in r[1][0][0] and "returned False" in r[2][0][0]
if __name__=="__main__":
    C.close([j],C.G.game_pids,print); p=j.root+r"\BepInEx\plugins\ForestOverlay.Practice.dll"; os.path.exists(p) and os.remove(p); print("practice file in copy 3:",os.path.exists(p))
    real(h,"key",0.3,"41",0.08); n=R.create(C,h,"HOST GAME"); open(T+r"\lobbynumber","w").write(n)
    def launch(args,root): R.set_up(root); return C.launch_outside(args,root)
    C.start(j,["+connect_lobby",n],launch,print,C.answers); C.until("invited",60,lambda:C.INVITED in j.log_since(0)); folder0()
    j.do("wait 1","call %s AutoJoinAfterMPInvite.OnClientNewGame"%C.TITLE); C.until("lobby",40,lambda:j.get("static:CoopLobby","IsInLobby")=="True")
    C.until("tool joined",30,lambda:"Co-op run: joined '" in j.log_since(0)); print("joined")

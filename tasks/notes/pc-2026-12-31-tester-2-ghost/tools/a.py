# both up, the teammate's copy with the practice file, in the host's lobby
from watch import *
assert not os.path.exists(h.root+r"\BepInEx\plugins\ForestOverlay.Practice.dll") and os.path.exists(j.root+r"\BepInEx\plugins\ForestOverlay.Practice.dll")
print("refusal:",C.refusal([h.root,j.root]))
if C.refusal([h.root,j.root]): sys.exit(2)
def launch(args,root): R.set_up(root); return C.launch_outside(args,root)
C.start(h,[],launch,print,C.at_title); h.do("newrun coop-try Normal"); n=R.create(C,h,"HOST GAME")
C.start(j,["+connect_lobby",n],launch,print,C.answers); C.until("invited",60,lambda:C.INVITED in j.log_since(0))
j.do("wait 1","call %s AutoJoinAfterMPInvite.OnClientNewGame"%C.TITLE); C.until("in the lobby",60,lambda:j.get("static:CoopLobby","IsInLobby")=="True"); time.sleep(3)
pic("a-lobby"); say(j,0,"Co-op run|Run mode|ractice file|practice pack",10)

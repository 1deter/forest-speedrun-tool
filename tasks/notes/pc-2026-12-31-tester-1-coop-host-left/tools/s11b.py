# step 11, part 2: save (the game's own JustSave), leave, CONTINUE into the same running game
from leave import *
from s11a import folder0
SV=os.path.join(os.environ["USERPROFILE"],"AppData","LocalLow","SKS","TheForest")
def files(): return {os.path.relpath(os.path.join(d,f),SV) for d,_,fs in os.walk(SV) for f in fs}
row=j.run("type GameStats all")[0][0]; print("GameStats object:",row[:3])
if any("player" in r.lower() for r in row[1:]): raise SystemExit("under the player: not saved")
folder0(); before=files(); print(j.run("call static:TheForest.Utils.LocalPlayer Stats.JustSave")[0]); time.sleep(3)
new=files()-before; print("new files:",[re.sub(r"\d{12,}","<id>",re.sub(r"[0-9a-f]{8}-[0-9a-f-]+","<guid>",f)) for f in new])
if not new: say(j,j.log_size()-4000,"xception|not find",8); raise SystemExit("NO SAVE WRITTEN")
assert all(f.startswith("0"+os.sep) for f in new)
pic("s11-saved",(j,)); n=C.until("number",10,lambda:C.lobby_number(h)); a=marks("s11"); leave(); time.sleep(2); folder0()
b=j.log_size(); j.do("wait 1","call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s"%(C.TITLE,n)); C.until("invited",40,lambda:C.INVITED in j.log_since(b)); time.sleep(1.5); pic("s11-invited",(j,)); folder0()
j.do("call %s AutoJoinAfterMPInvite.OnClientContinueGame"%C.TITLE); t=time.time(); shots=0; line=None
while time.time()-t<70 and shots<3:
    line=line or logwait(j,b,r"[^\n]*(saved character)[^\n]*",0.3)
    if line: pic("s11-c%d"%shots,(j,)); print("%.1f s"%(time.time()-t)); shots+=1; time.sleep(1)
print("line:",line); say(j,b,"Co-op run|Run mode|xception",14); say(h,a[0]); print("init:",j.run("get static:TheForest.Utils.GameSetup Init")[0][0])

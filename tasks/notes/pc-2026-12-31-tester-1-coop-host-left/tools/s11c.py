# step 11 again: a NEW lobby of the host (no player has left it), the test's own saved character under its guid in folder 0, CONTINUE
from s11b_lib import *
j.do("call static:UnityEngine.Application LoadLevel TitleScene"); C.until("title",40,lambda:C.at_title(j)); time.sleep(2)
real(h,"key",0.3,"41",0.08); n=R.create(C,h,"HOST GAME"); time.sleep(2)
guid=h.get("static:CoopLobby","Instance.Info.Guid"); assert re.match(r"^[0-9a-f-]{36}$",guid)
cs=os.path.join(SV,"0","Multiplayer","cs"); mine=[f for f in os.listdir(cs)]; assert len(mine)==1; shutil.copyfile(os.path.join(cs,mine[0]),os.path.join(cs,guid)); print("character copied to the new lobby's guid")
folder0(); b=j.log_size(); j.do("wait 1","call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s"%(C.TITLE,n)); C.until("invited",40,lambda:C.INVITED in j.log_since(b)); time.sleep(1); folder0()
j.do("call %s AutoJoinAfterMPInvite.OnClientContinueGame"%C.TITLE); C.until("lobby",30,lambda:j.get("static:CoopLobby","IsInLobby")=="True"); print("in the lobby"); time.sleep(3)
a=marks("s11c"); C.begin(h,print); t=time.time(); shots=0; line=None
while time.time()-t<50 and shots<3:
    line=line or logwait(j,b,r"[^\n]*(saved character)[^\n]*",0.3)
    if line: pic("s11-c%d"%shots,(j,)); print("%.1f s"%(time.time()-t)); shots+=1; time.sleep(1.5)
    try:
        if h.get("static:Clock","planecrash")=="True" and time.time()-t>14: h.do("press Jump 3")
    except C.Stopped: pass
print("line:",line); print("folder",[re.sub(r"\d{8,}","<id>",x) for x in j.run("call static:TheForest.Utils.SaveSlotUtils GetUserPath")[0][0]])
print("host:",logwait(h,a[0],r"Run mode: attempt \d+ started",25)); real(h,"key",0.2,"11",0.3); time.sleep(3); pic("s11-run"); say(j,b,"Co-op run|Run mode: (attempt|new)",10); say(h,a[0],"Co-op run|Run mode: attempt",6)

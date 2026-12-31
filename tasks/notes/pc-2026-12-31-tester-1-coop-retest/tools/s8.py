# step 8: a lobby, BACK, CREATE LOBBY again, BACK twice to the title; then R6: the game's own HOST GAME by hand, F7 there
from leave import *
scr=lambda:h.get(C.SCREEN,"CoopSteamNGUI._currentScreen")
def back(): real(h,"click",0.3,132,1001)
a=marks("s8"); back(); C.until("HOST GAME again",15,lambda:scr()=="LobbySetup"); print("BACK in the lobby: HOST GAME")
C.until("teammate at the title",20,lambda:C.at_title(j)); time.sleep(2.2); say(j,a[1])
b=h.log_size(); n=R.create(C,h,"HOST GAME"); print("host:",logwait(h,b,r"Co-op run: the lobby is open[^\n]*",8))
c=j.log_size(); j.do("wait 1","call %s AutoJoinAfterMPInvite.SetInvitedToGameId %s"%(C.TITLE,n)); R.join(C,j,c)
b=marks("s8t"); back(); C.until("HOST GAME",15,lambda:scr()=="LobbySetup"); time.sleep(0.5); back(); C.until("host at the title",20,lambda:C.at_title(h)); time.sleep(0.8); pic("s8-title"); time.sleep(1.5); say(h,b[0]); say(j,b[1])

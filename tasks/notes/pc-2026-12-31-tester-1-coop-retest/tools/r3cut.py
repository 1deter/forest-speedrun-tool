from endlib import *
for x in (h,j): real(x,"key",0.2,"11",0.3)
b={h:lab(h,0),j:lab(j,1.5)}; a=marks("r3cut")
for x in (h,j): take(x,b[x])
print(logwait(h,a[0],r"Co-op run: every player at the end panel[^\n]*",12)); print(logwait(h,a[0],r"Game event: end-crash[^\n]*",12)); time.sleep(1); pic("r3cut-scene")
print("views",[x.get(LP,"Inventory.CurrentView") for x in (h,j)]); m=marks("r3cutf"); t=time.time(); real(h,"key",0.2,"41",0.08)
C.until("HOST GAME",40,lambda:h.get(C.SCREEN,"CoopSteamNGUI._currentScreen")=="LobbySetup"); print("HOST GAME %.0f s after F7"%(time.time()-t)); time.sleep(2.2); pic("r3cut-hostgame")
say(h,a[0],"Co-op run|Run mode: (attempt|new)|Run start|finished|end-crash",14); say(j,a[1],"Co-op run|Run mode: attempt|finished",6); print("teammate at title:",bool(C.at_title(j)))

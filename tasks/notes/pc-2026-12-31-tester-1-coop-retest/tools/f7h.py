# the host's real F7: python f7h.py <tag> [menu|options]
from leave import *
tag=sys.argv[1]; how=sys.argv[2] if len(sys.argv)>2 else ""
if how: real(h,"key",0.3,"01",0.08); time.sleep(0.5); print("menu open, view:",h.get(LP,"Inventory.CurrentView"))
if how=="options":
    real(h,"click",0.3,215,548); time.sleep(1.5); pic(tag+"-options",(h,)); h.do("call static:ForestOverlay.Game.MenuClose TogglePause","wait 1.5"); print("menu closed on its OPTIONS page, view:",h.get(LP,"Inventory.CurrentView"))
pic(tag+"-before",(h,)); a=marks(tag); t=time.time(); real(h,"key",0.3,"41",0.08)
C.until("HOST GAME",25,lambda:h.get(C.SCREEN,"CoopSteamNGUI._currentScreen")=="LobbySetup"); print("HOST GAME %.0f s after F7"%(time.time()-t))
time.sleep(2.2); pic(tag+"-hostgame",(h,)); say(h,a[0])

# HOST clicked with the real mouse on the category's page: python host.py <tag> [seconds after the click to press the real Esc]
from leave import *
tag=sys.argv[1]; a=marks(tag); t=time.time()
if "asked" not in sys.argv: real(h,"click",0.3,1785,1021)
time.sleep(0.4)
real(h,"click",0.2,1243,490)   # PLAY ANYWAY: the test bridge makes every run here not valid
sys.argv=[x for x in sys.argv if x!="asked"]
if len(sys.argv)>2:
    c=time.time()
    time.sleep(max(0,float(sys.argv[2])-0.35)); real(h,"key",0.3,"01",0.08); print("Esc about %.1f s after the click"%(time.time()-c-0.1)); pic(tag+"-esc",(h,))
C.until("HOST GAME",25,lambda:h.get(C.SCREEN,"CoopSteamNGUI._currentScreen")=="LobbySetup"); print("HOST GAME after %.0f s"%(time.time()-t))
time.sleep(0.7); pic(tag+"-hostgame",(h,)); say(h,a[0])

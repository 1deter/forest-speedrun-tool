# HOST clicked in the run, the real Esc after it, the menu's state read every 0.1 s meanwhile: python esc2.py <tag> <seconds>[,<seconds>...]
from leave import *
tag=sys.argv[1]; at=[float(x) for x in sys.argv[2].split(",")]
real(h,"key",0.3,"01",0.08); print("real Esc in play, view:",h.get(LP,"Inventory.CurrentView")); real(h,"key",0.3,"01",0.08); print("again:",h.get(LP,"Inventory.CurrentView"))
mm=re.search(r"#-?\d+","\n".join(h.run("type MenuMain all")[0][0])).group(0)
real(h,"key",0.3,"3C",0.08); time.sleep(1.0); a=marks(tag); real(h,"click",0.3,1785,1021); time.sleep(0.4)
q=["get %s Inventory.CurrentView"%LP,"get %s GameObject.activeInHierarchy"%mm,"get static:UnityEngine.Time realtimeSinceStartup"]
p=h.post(*((q+["wait 0.08"])*45))
time.sleep(0.3)
import sendinput as SI
SI.game_root=lambda *a: h.root
SI.point_at(1243,490); time.sleep(0.1); d,u=SI.MOUSE_DOWN_UP["left"]; SI.mouse(0,0,0,d); time.sleep(0.05); SI.mouse(0,0,0,u); c=time.time()
for x in at:
    time.sleep(max(0,x-(time.time()-c)))
    if SI.game_focused(): SI.key(1,False); time.sleep(0.08); SI.key(1,True); print("Esc at %.2f s"%(time.time()-c-0.08))
try: r=h.collect(p,30)
except C.Stopped as e: r=[]; print(e)
v=[C.value(l[0]) if l and not e else "ERR" for l,e in r if not (l==[] and not e)]
last=None; t0=None
for i in range(0,len(v)-2,3):
    if t0 is None and v[i+2]!="ERR": t0=float(v[i+2])
    s=(v[i],v[i+1])
    if s!=last: print("  +%s view %s, menu on %s"%("?" if v[i+2]=="ERR" else "%.2f"%(float(v[i+2])-t0),v[i],v[i+1])); last=s
C.until("HOST GAME",25,lambda:h.get(C.SCREEN,"CoopSteamNGUI._currentScreen")=="LobbySetup"); print("HOST GAME %.0f s after the click"%(time.time()-c))
time.sleep(2.2); pic(tag+"-hostgame",(h,)); say(h,a[0],RX+"|steam server|connected to steam|Steam")

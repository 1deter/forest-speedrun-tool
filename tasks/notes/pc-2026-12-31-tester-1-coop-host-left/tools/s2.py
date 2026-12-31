from endlib import *
from PIL import Image
def full(tag):
    p=os.path.join(j.bridge,"r-%s.png"%tag); j.run("shot r-"+tag,timeout=20); end=time.time()+8
    while time.time()<end:
        try: im=Image.open(p); im.load(); im.convert("RGB").save(T+"\\pics\\%s-full.png"%tag); print("picture",tag,im.size); return
        except Exception: time.sleep(0.3)
print("run state both:",[x.get(LP,"Inventory.CurrentView") for x in (h,j)])
a=marks("s2"); t=time.time(); h.do("call %sStartNewGame F7 Normal planecrashPos1"%RM)
print("host left line:",logwait(j,a[1],r"Co-op run: (the host left|the lobby's data)[^\n]*",8),"%.1f s after F7"%(time.time()-t))
full("s2a"); print("%.1f s"%(time.time()-t)); time.sleep(1); full("s2b"); print("%.1f s"%(time.time()-t))
time.sleep(max(0,22-(time.time()-t))); full("s2c"); print("%.1f s"%(time.time()-t))
print("lines that say it:",len(re.findall("host left the game",j.log_since(a[1]))), "host screen",h.get(C.SCREEN,"CoopSteamNGUI._currentScreen"))
say(j,a[1],RX+"|Notice|P2P|onnection",15)

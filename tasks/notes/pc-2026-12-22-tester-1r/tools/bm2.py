"""bm2.py <tag>: bomb run with fast window grabs (~15/s), real time beside; thrown: 29 far, 29 at the tree, sticky at the tree, dynamite"""
from z import *
import threading, json
from PIL import ImageGrab
from ctypes import wintypes as w
TAG=sys.argv[1]; EL="get BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"; HT="get %s AnimControl.fullBodyLayerPos"%LP
L=fire
def rect():
    u=ctypes.windll.user32; h=u.GetForegroundWindow(); r=w.RECT(); u.GetClientRect(h,ctypes.byref(r)); p=w.POINT(0,0); u.ClientToScreen(h,ctypes.byref(p)); return p.x,p.y,p.x+r.right,p.y+r.bottom
import ctypes
FR=[]; stop=[False]; rec=[False]
def grabber(bb):
    while not stop[0]:
        if not rec[0]: time.sleep(.01); continue
        t=time.time(); im=ImageGrab.grab(bb,all_screens=True).resize((960,540)); FR.append((t,im)); time.sleep(max(0,.07-(time.time()-t)))
def el(): 
    a=time.time(); v=float(G(EL.split(" ",1)[1])); return v,(a+time.time())/2
p=os.path.getsize(q.LOG)
t=R(["set static:Cheats GodMode true","call %s Inventory.AddItem 29 5 true false null"%LP,"call %s Inventory.AddItem 175 5 true false null"%LP,"call %s Inventory.InventoryItemViewsCache.get_Item 29"%LP,"select zzbm","restart zzbm","wait 1.2","call %s Inventory.Equip 29 false"%LP,"wait 1.8"])
V=re.findall(r"(#-\d+) 'CraftedBomb",t); front(); th=threading.Thread(target=grabber,args=(rect(),)); th.start()
key("11",.1)
def go(sec): rec[0]=True; time.sleep(sec); rec[0]=False
def throw(sec,h=.08):
    rec[0]=True; time.sleep(.1); L(h); time.sleep(sec); rec[0]=False
throw(4.6); v,t=el(); off=t-v
move(12,-60,0); throw(4.6)
R(["set %s InventoryItemView.ActiveBonus StickyProjectile"%v for v in V]+["call %s Inventory.Equip 29 false"%LP,"wait 1.2"]); throw(4.6)
R(["call %s Inventory.Equip 175 false"%LP,"wait 2.5"]); throw(6,1.6)
R(["call %s Inventory.Equip 29 false"%LP,"wait 1.8"]); move(8,0,90); pp=P(); throw(5.5); print("boost",pp,"->",P())
S(TAG+"z",w=600); print("health",G(LP+" Stats.Health"),P()); R(["tp 428 79 -4","wait 1.5"]); stop[0]=True; th.join()
os.makedirs(r"..\fr\%s"%TAG,exist_ok=True)
for t,im in FR: im.save(r"..\fr\%s\%07.3f.jpg"%(TAG,t-off),quality=85)
print(len(FR),"frames"); print("\n".join(x[:260] for x in log(p,"Replay props|finished|xception")))

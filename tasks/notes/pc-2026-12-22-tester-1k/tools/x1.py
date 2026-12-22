"""WATCH with the inventory open, then with the book open"""
from wt import *
import z; z.PRE="x"
VW=lambda: G(LP+" Inventory.CurrentView")
MODE=sys.argv[1]; z.PRE="x"+MODE[0]
if "Inventory" in VW(): key("0F"); time.sleep(1.2)
R(["tab practice","wait .5"])
ck(64,173); time.sleep(.4); key(ESC); time.sleep(.6)
R(["call BepInEx_Manager OverlayPlugin._host._modules[runtimer].AbortRun"])
p=pos(); key("0F" if MODE=="inv" else "21"); time.sleep(1.2); print("view",VW()); st(MODE+" open")
key(F2); time.sleep(.8); st("F2 over it")
if not has_watch(): ck(630,247); time.sleep(.4)
print("has WATCH",has_watch()); st("before WATCH"); ck(800,510); time.sleep(.5); st("0.5 s after"); time.sleep(1.8); st("2.3 s after"); print("view",VW())
key("0F" if MODE=="inv" else "21"); time.sleep(.8); st("its key"); print("view",VW()); key(ESC); time.sleep(1.5); st("ESC"); print("view",VW(),"open",OPEN())
L(p,"|player yet|main camera|eplay|Practice:"); sheet(3)

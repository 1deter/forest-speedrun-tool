from wt import *
import z; z.PRE="v"
VW=lambda: G(LP+" Inventory.CurrentView"); RC="BepInEx_Manager OverlayPlugin._host._modules[practicerun]"
def pr(l,sc,shot=False):
    a=VW(); p=P(); key(sc,.08); time.sleep(.9); b=VW(); print("%-22s view %s -> %s  pos %s -> %s"%(l,a,b,p,P())); shot and st(l); return b
if OPEN()!="True": key(F2); time.sleep(.6)
ck(64,173); time.sleep(.4); key(ESC); time.sleep(.6); print("open",OPEN())
key("1A"); time.sleep(.3); R(["call BepInEx_Manager OverlayPlugin._host._modules[runtimer].AbortRun"])
print("--- replay"); p=pos(); watch(hold=.6); key("39"); time.sleep(.2); st("replay paused"); 
for l,k in(("TAB","0F"),("F","21"),("E","12"),("G","22"),("Q","10")): pr(l+" in replay",k,l in("TAB","F"))
key("39"); time.sleep(.2); pr("TAB playing","0F",1)
pr("SPACE playing","39"); 
SPD=lambda: [G(RC+"."+k) for k in("_speedAt",)]
st("before UP"); key("C8" if 0 else "48"); time.sleep(.2); st("UP"); key("50"); key("50"); time.sleep(.2); st("DOWN DOWN")
key(ESC); time.sleep(1.5); st("after ESC"); pr("TAB after","0F",1); pr("TAB closes","0F"); pr("F after","21"); pr("F closes","21")
pr("SPACE jump","39"); watch(); st("second WATCH"); L(p); sheet(3)

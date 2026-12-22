from wt import *
z.PRE="en"
def LL(p,pat): print("   "+"\n   ".join(x[:150] for x in log(p,pat)))
key(ESC); time.sleep(.8); R(["restart s-3a58ac22f1ef","wait 2.5"]); print("view",G("%s Inventory.CurrentView"%LP))
key(F2); time.sleep(.6); ck(64,192); ck(630,247); time.sleep(.4); st("picked"); key(F2); time.sleep(.6)
p=pos(); key(F2); time.sleep(.6); key("19"); time.sleep(.5); st("P once"); LL(p,"[Pp]in"); p=pos(); key("19"); time.sleep(.4); st("P again"); LL(p,"[Pp]in"); key(F2); time.sleep(.5)
p=pos(); key(F2); time.sleep(.6); key(ENT); time.sleep(2.5); st("ENTER after F2"); LL(p,"Replay camera: (on|off)|xception"); key(ESC); time.sleep(1.5)
# find line
p=pos(); key(F2); time.sleep(.6); ck(80,132); typ("tes"); time.sleep(.3); key(ENT); time.sleep(1.2); st("ENTER in find"); LL(p,"Replay camera|xception|Spot|spot"); 
ck(80,132); [key("0E") for _ in range(4)]; key(ESC); time.sleep(.3); print("open",OPEN())
if OPEN()!="True": key(F2); time.sleep(.6)
p=pos(); ck(117,110); time.sleep(.8); st("ONLINE"); key(ENT); time.sleep(1); st("ONLINE ENTER"); LL(p,".")
ck(57,110); time.sleep(.4); sheet(3)

from wt import *
z.PRE="f6"
c=lambda: open(SG,encoding="utf-8-sig").read().count("\n[segment]")
SG=os.path.join(q.ROOT,r"BepInEx\config\ForestOverlay\segments\my-segments.txt")
if OPEN()=="True": key(F2); time.sleep(.5)
a=c(); p=pos(); key(F2); time.sleep(.6); key("40"); time.sleep(1.5); st("F6"); print("spots",a,"->",c(),log(p,"[Ss]pot|xception")); 
key(ENT); time.sleep(.6); st("ENTER ends the name"); print("open",OPEN(),"replay",log(p,"Replay camera"))
R(["tab views","wait .4"]); ck(300,194); typ("5"); key(ENT); time.sleep(.6); st("typed value ENTER"); print(log(p,"Replay camera|eleport|xception")); sheet(3)

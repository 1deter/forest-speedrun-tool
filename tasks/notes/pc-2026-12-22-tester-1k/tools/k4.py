from wt import *
import z; z.PRE="k"
VW=lambda: G(LP+" Inventory.CurrentView").split()[0]; YAWV=lambda: V(R([LOOK]),"eulerAngles")
R(["select s-3a58ac22f1ef","tab close"]); p=pos(); watch(hold=1.5); st("replay"); key(ESC); time.sleep(1.5); st("after ESC")
a=P(); dn("11"); time.sleep(.6); S("kw",crop=(0,780,340,1080),w=340,wait=.02); up("11"); time.sleep(.2); print("W walk",a,"->",P())
a=YAWV(); move(10,30,0); time.sleep(.2); print("mouse look",a,"->",YAWV())
y0=P(); dn("39"); time.sleep(.2); y1=P(); up("39"); time.sleep(1); print("jump",y0,y1)
for l,k in(("TAB","0F"),("book F","21")):
    b=VW(); key(k); time.sleep(1.1); c=VW(); key(k); time.sleep(1.1); print(l,b,c,VW())
h=R([q.HELD])[-160:]; key("10"); time.sleep(1.2); h2=R([q.HELD])[-160:]; print("lighter Q",re.findall(r"\] (.*)",h)[:1],re.findall(r"\] (.*)",h2)[:1]); st("after Q")
front(); I.mouse(0,0,0,2); time.sleep(.12); I.mouse(0,0,0,4); time.sleep(.15); st("attack click")
key(ESC); time.sleep(.8); st("pause menu"); print(VW()); key(ESC); time.sleep(.8); print(VW()); L(p); sheet(3)

from en0 import *
TS="static:UnityEngine.Time timeScale"
for k,(c,hold) in enumerate([("11",0),("11",.15),("1E",.4),("39",.1)]):
    p=won("zzfr"); a=P(); dn(c); time.sleep(.2); dn(ESC); time.sleep(.05); up(ESC); time.sleep(hold); up(c); time.sleep(1.2)
    print(k,c,"on",G(PR+"._camOn"),"scale",G(TS),"clock",G("BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Clock"),"pos",a,P(),[x[:120] for x in log(p,"hold ended|held after|world waits|camera: off")][-4:])
    if k==0: S("e6",w=640,wait=0)
key("11",.15); time.sleep(.4); print("tap W: scale",G(TS),"clock",G("BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Clock"))

from wt import *
import subprocess
ns=[]; ROW=int(sys.argv[1]); GO=((1,.4),(1,.12)) if ROW==207 else ()
def sh(n): S(n,w=960,wait=.05); ns.append(n)
RT="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"
print(R(["call %s.CycleComparison"%RT,"get %s._compareCfg.Value"%RT]*1)[-250:]); print(R(["set static:PlayerPreferences Volume 0.3"])[-300:])
tp=lambda *a: "tp %.2f %.2f %.2f 90"%a
def go(g,mid=None):
    R(["go zz-snd1","wait 1.6",tp(814.59,86.20,621.46),"wait %s"%g,tp(831.95,87.5,620.12),"wait %s"%g])
    if mid: sh(mid)
    R([tp(861.34,86.64,618.83),"wait .8"])
for _ in range(5):
    if '"Best"' in G("%s._compareCfg.Value"%RT): break
    R(["call %s.CycleComparison"%RT])
print(G("%s._compareCfg.Value"%RT))
for sp,g in GO: go(g)
sh("vs0"); p=pos()
key(F2); time.sleep(.6); R(["select zz-snd1","tab practice","wait .4"]); sh("vs1")
ck(700,ROW); time.sleep(.4)
assert has_watch(); ck(800,510); t0=time.time()
while not log(p,"Replay camera: on") and time.time()-t0<20: time.sleep(.05)
sh("vs2"); time.sleep(.3); sh("vs3"); time.sleep(2.5); key(ESC); time.sleep(2); sh("vs4")
print("sounds from the WATCH click to its end:",len(log(p,"^play "))); print("\n".join(log(p,"Replay camera|^play|xception")))
if OPEN()=="True": key(F2); time.sleep(.3)
go(.3,"vs5"); sh("vs6"); print("volume back",R(["set static:PlayerPreferences Volume 0"])[-120:])
subprocess.run([sys.executable,"sh.py","vs_all","3","640"]+ns)

for n in ("vs3","vs5"):
    from PIL import Image as I2
    I2.open(os.path.join(q.DIR,n+".png")).convert("RGB").crop((1500,20,1910,270)).resize((820,500)).save("../shots/%sc.jpg"%n)
subprocess.run([sys.executable,"sh.py","vs_c","2","820","vs3c","vs5c"])

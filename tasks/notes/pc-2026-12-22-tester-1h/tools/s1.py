from z import *
import z; z.PRE="s"
ck=lambda x,y: click(x*2,y*2); pos=lambda: os.path.getsize(q.LOG)
HB="BepInEx_Manager OverlayPlugin._host.Hotkeys._bindings"
def L(p): print("   "+"\n   ".join(x[:170] for x in log(p,"Replay camera: (off|put|on)|armed|Restart|xception|Teleport|Noclip|restoring the")))
def watch(): key(F2); time.sleep(.6); ck(64,173); ck(630,247); ck(773,510); time.sleep(2.2)
n=int(re.search(r"\d+",G(HB+".Count")).group()); t=R(["get %s[%d].Id"%(HB,i) for i in range(n)]); ids=re.findall(r'\.Id = "([^"]*)"',t); k=ids.index("practice.goToSpot")
old=G("%s[%d].Entry.Value"%(HB,k)); print(k,old)
R(["set %s[%d].Entry.Value F7"%(HB,k)])
p=pos(); watch(); st("watch"); key("41"); time.sleep(3); st("F7 in replay"); L(p)
p=pos(); watch(); R(["go s-3a58ac22f1ef","wait 2"]); st("bridge go"); L(p)
R(["set %s[%d].Entry.Value %s"%(HB,k,old.split()[0])])
R(["tp 428 78.48 -4","wait 2"]); key("4A"); time.sleep(.6); a=xyz(); flyto(a[0],a[1]+12,a[2],1); st("noclip up"); p=pos(); watch(); st("watch from noclip"); key(ESC); time.sleep(1.5); st("after ESC"); print("ground",G("%s FpCharacter.Grounded"%LP),"health",G("%s Stats.Health"%LP)); L(p); dn("11"); time.sleep(.5); up("11"); time.sleep(.3); st("walked"); sheet(3)

from z import *
import z
ck=lambda x,y: click(x*2,y*2); pos=lambda: os.path.getsize(q.LOG)
HB="BepInEx_Manager OverlayPlugin._host.Hotkeys._bindings"
def L(p,more=""): print("   "+"\n   ".join(x[:170] for x in log(p,"Replay camera: (off|put|on)|armed|Restart|xception|Teleport|Noclip|restoring the"+more)))
def has_watch():
    S("wt_",crop=(1510,1000,1640,1040),w=130,wait=.05); im=Image.open(os.path.join(SH,"wt_.jpg"))
    return sum(1 for a in im.getdata() if a[0]>150 and a[1]>120 and a[2]<90)>25
def watch(row=247,hold=2.2):
    key(F2); time.sleep(.6)
    if not has_watch(): ck(630,row); time.sleep(.4)
    assert has_watch(),"no WATCH"; ck(800,510); time.sleep(hold)
def keyidx(i):
    n=int(re.search(r"\d+",G(HB+".Count")).group()); t=R(["get %s[%d].Id"%(HB,j) for j in range(n)]); return re.findall(r'\.Id = "([^"]*)"',t).index(i)

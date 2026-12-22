"""rl3.py: own lighter lit, WATCH from the list by clicks; during it the menu again, the other row, WATCH: does the runner's lighter light"""
from bw import *
import subprocess
FL="%s Inventory.DefaultLight._lighterFlame.activeSelf"%LP; k=1920/1100.; N=[]
def sh(n,wait=.05): S("rx_"+n,w=640,wait=wait); N.append("rx_"+n)
ck=lambda x,y,n:(click(x*k,y*k),sh(n))
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","tab close","select zzn","restart zzn","wait .5","call %s Inventory.StashEquipedWeapon false"%LP,"wait .8","call %s Inventory.Equip 80 false"%LP,"wait 2.4"])
for _ in range(4):
    if G(FL)=="True": break
    key("10"); time.sleep(2.5)
R(["restart zzn","wait .8"]); print("own flame",G(FL)); sh("0own"); p=os.path.getsize(q.LOG)
def W_():
    im=ImageGrab.grab(rect(),all_screens=True).crop((1570,1005,1670,1035)); return sum(1 for q_ in im.getdata() if q_[0]>150 and q_[1]>120 and q_[2]<90)>25
def SEL(y):
    im=ImageGrab.grab(rect(),all_screens=True).crop((1210,int(y*k)-8,1290,int(y*k)+8)); return sum(1 for q_ in im.getdata() if q_[0]>150 and q_[1]>120 and q_[2]<90)>25
def pick(y,a):
    key("3C"); time.sleep(.45); sh(a+"menu"); W_() or ck(730,y,a+"row"); assert a=="b" or W_(),"no WATCH"
    if a=="b": ck(730,y,a+"row") if not SEL(y) else None
    assert W_(),"no WATCH"; ck(914,585,a+"watch"); t0=time.time()
    while G(PR+"._camOn")!="True" and time.time()-t0<10: time.sleep(.1)
    R(["set %s.Paused true"%CK])
    for t in (3.2,10): R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T"))),"wait .5"]); sh(a+"t%d"%t)
    print(a,"flame on the copy","-","T",G(CK+".T"))
pick(258,"a"); pick(237,"b"); print("own flame during",G(FL)); key(ESC); time.sleep(1.2); sh("esc"); print("own flame after ESC",G(FL))
print("\n".join(x[:170] for x in log(p,"Replay camera: (on|off|play)|Held|xception|rror"))); subprocess.run([sys.executable,"sh.py","rx_all","4","480"]+N)

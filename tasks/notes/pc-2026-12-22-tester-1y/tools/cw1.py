"""cw1.py: a walk with turns through a cave (zzcw), lighter lit"""
from lt import *
D=os.path.dirname(q.DIR); sp="zzcw"; FL="%s Inventory.DefaultLight._lighterFlame.activeSelf"%LP
open(D+r"\segments\zz-cw.txt","w").write(open("../keep/zz-n.txt").read().replace("zzn",sp).replace("zz nosave","zz cave walk")); os.makedirs(D+r"\runs\%s"%sp,exist_ok=True)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select "+sp,"go "+sp,"wait 5","call %s Inventory.Equip 80 false"%LP,"wait 1"])
for _ in range(5):
    if G(FL)=="True": break
    key("10"); time.sleep(2.2)
print("flame",G(FL),"cave",G("%s IsInCaves"%LP)); S("cw0",w=640)
TR=[]
def t(dx,n=16): return lambda:(move(n,dx,0),TR.append(P()))
def w(d): return lambda:(dn if d else up)("11")
A=[(0,w(1)),(.3,lambda:R(["tp -1300.3 -180.5 1226.3 262"])),(5,t(12)),(7,t(-24)),(9,t(12)),(11.5,t(60)),(14,t(-12)),(16.5,t(12)),(19,t(-60)),(21,w(0))]
for f in os.listdir(D+r"\runs\%s"%sp): os.remove(D+r"\runs\%s\%s"%(sp,f))
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"])
rec(sp,A,"cw",1.5); print(TR); f=[x for x in os.listdir(D+r"\runs\%s"%sp) if ".run" in x]; print(f)
import shutil; shutil.copy(D+r"\runs\%s\%s"%(sp,f[-1]),"../runs/cavewalk.run")

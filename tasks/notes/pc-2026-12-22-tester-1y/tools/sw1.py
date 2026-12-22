"""sw1.py: step 8: a run with strikes, the lighter, a swim and a dive in the sea, back on land, lighter again; probe beside it"""
from lt import *
D=os.path.dirname(q.DIR); sp="zzsw"; SP="static:ForestOverlay.Game.SoundProbe"
FL="%s Inventory.DefaultLight._lighterFlame.activeSelf"%LP
open(D+r"\segments\zz-sw.txt","w").write(open("../keep/zz-bm.txt").read().replace("zzbm",sp).replace("zz bombs","zz swim")); os.makedirs(D+r"\runs\%s"%sp,exist_ok=True)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select "+sp,"go "+sp,"wait 1.5","call %s Inventory.StashLeftHand"%LP,"wait 1","call %s Begin"%SP])
K=lambda c,h=.08:(lambda:key(c,h)); B=lambda *c:(lambda:R(list(c)))
SW="%s AnimControl.swimming"%LP
def look(): print("[swim",G(SW),"flame",G(FL),"pos",P(),"]",end=" ")
def snap(n): return lambda:(look(),S(n,w=640,wait=0))
A=[(0,K("11",.3)),(.6,B("call %s Inventory.Equip 80 false"%LP)),(2.5,K("10")),(9,snap("sw_a")),(12,B("tp 1400 42 700 90")),(14,lambda:dn("11")),(16,snap("sw_b")),(18.5,lambda:move(12,0,25)),(21,snap("sw_c")),(23,lambda:move(12,0,-25)),(25,lambda:up("11")),(25.5,B("tp 534 84 85.6 0")),(28,snap("sw_d")),(29,K("10")),(35,snap("sw_e")),(37,K("10")),(39,K("1F",.2))]
rec(sp,A,"sw",1.5); print("\n".join(l for l in R(["call %s Report"%SP,"call %s End"%SP]).splitlines() if re.search("ighter|start\(\)|wim|ater",l))); print(os.listdir(D+r"\runs\%s"%sp))
import subprocess; subprocess.run([sys.executable,"sh.py","sw_all","3","480"]+["sw_"+x for x in "abcde"])

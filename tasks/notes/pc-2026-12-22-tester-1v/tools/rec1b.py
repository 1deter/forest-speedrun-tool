"""rec1.py: item 1's run on zzt119w: 3 timed bombs at the cannibals (blasts, bodies), axe hits; live grabs on the run's clock"""
from z import *
from bw import Grab
EL="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"
R(["set static:Cheats GodMode true","select zzt119w","restart zzt119w","wait 2.2","call %s Inventory.AddItem 29 5 true false null"%LP,"call %s Inventory.Equip 29 false"%LP,"wait 1.5"])
def can(): 
    c=re.findall(r"^#\S+  .*?  \(([^)]*)\)  ([\d.]+) m",R(["type mutantTypeSetup 120"]),re.M); return [[float(v) for v in x[0].split(",")] for x in c]
p=os.path.getsize(q.LOG); key("11",.1); g=Grab(); a=time.time(); v=float(G(EL)); off=(a+time.time())/2-v
def mk(n): print("%5.1f %s"%(time.time()-off,n),flush=True)
for k in range(3):
    c=can(); me=[float(x) for x in P().strip("()").split(",")]; c.sort(key=lambda x:sum(1 for y in c if sum((i-j)**2 for i,j in zip(x,y))<36),reverse=True)
    x,y,z=c[0]; import math; yaw=math.degrees(math.atan2(0,-1)); R(["tp %.2f %.2f %.2f 0"%(x,y+.6,z-3),"wait .3","call %s Inventory.Equip 29 false"%LP,"wait .9"]); [R(["set %s EnemyHealth.Health 5"%h for h in re.findall(r"^(#\S+)  .*?\([^)]*\)  [\d.]+ m",R(["type EnemyHealth 40"]),re.M)]) if k else 0]; mk("bomb %d near %d"%(k,len(c))); fire(); time.sleep(.5); R(["call %s Inventory.Equip 80 false"%LP]); dn("1F"); time.sleep(1.2); up("1F"); time.sleep(2.3); mk("after")
R(["call %s Inventory.Equip 80 false"%LP,"wait .8"]); hs=re.findall(r"^(#\S+)  .*?\([^)]*\)  ([\d.]+) m",R(["type EnemyHealth 25"]),re.M); print(len(hs),R(["call %s EnemyHealth.HitReal 500"%h for h,_ in hs[:4]])[-200:]); mk("axe")
for _ in range(4): fire(); time.sleep(1.4)
mk("dead %s"%len(re.findall(r"_Dummy",R(["type clsragdollify 60"])))); time.sleep(2.5); g.end("r1L",off); S("r1e",w=800,wait=.05); mk("end")
fin=re.search(r"^end .*?zone ([\d. -]+)",open(r"..\keep\zz-t119w.txt").read(),re.M).group(1).split(); R(["tp %s %s %s"%tuple(fin[:3]),"wait 1.5"]); print("\n".join(x[:300] for x in log(p,"Replay (props|sounds|bodies|actors): the run|finished|xception|rror")))

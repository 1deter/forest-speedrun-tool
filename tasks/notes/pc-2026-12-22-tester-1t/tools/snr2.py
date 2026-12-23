"""snr2.py: ~30 s run on zzt119w (18 cannibals): tree, swings, bag (Tab), book (B), bomb, a fight; probe beside it"""
from z import *
SP="static:ForestOverlay.Game.SoundProbe"
R(["set static:Cheats GodMode true","call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","select zzt119w","restart zzt119w","wait 2.2","call %s Inventory.AddItem 29 3 true false null"%LP,"call %s Inventory.Equip 80 false"%LP,"wait 1.2"])
t=R(["type TreeHealth 40"]); tr=re.findall(r"^(#\S+)  (\S.*?)  \(([^)]*)\)  ([\d.]+) m",t,re.M); print("trees",len(tr),tr[:2]); me=[float(v) for v in P().strip("()").split(",")]
p=os.path.getsize(q.LOG); R(["call %s Begin"%SP]); key("11",.1); t0=time.time()
def mk(n): print("%5.1f %s"%(time.time()-t0,n),flush=True)
if tr:
    x,y,z=[float(v) for v in tr[0][2].split(",")]; R(["tp %.2f %.2f %.2f 0"%(x,y+1.2,z-1.5),"wait .7"]); mk("tree"); S("q0",w=640,wait=.02)
    for _ in range(3): fire(); time.sleep(1)
mk("walk"); key("11",1.5); key("39"); time.sleep(.7)
mk("bag"); key("0F"); time.sleep(1.2); S("q1",w=640,wait=.02); key("0F"); time.sleep(1)
mk("book"); key("30"); time.sleep(1.6); S("q2",w=640,wait=.02); key("30"); time.sleep(1.2)
mk("cannibals"); c=re.findall(r"^#\S+  .*?  \(([^)]*)\)  ([\d.]+) m",R(["type mutantTypeSetup 120"]),re.M); print("near",len(c),c[:1])
if c: x,y,z=[float(v) for v in c[0][0].split(",")]; R(["tp %.2f %.2f %.2f"%(x+1.6,y+1,z),"call %s Inventory.Equip 80 false"%LP,"wait .6"])
for _ in range(4): fire(); time.sleep(.9)
S("q3",w=640,wait=.02); mk("bomb"); R(["call %s Inventory.Equip 29 false"%LP,"wait 1.5"]); fire(); time.sleep(3.8); S("q4",w=640,wait=.02); mk("end")
R(["call %s End"%SP]); fin=re.search(r"^end .*?zone ([\d. -]+)",open(r"..\keep\zz-t119w.txt").read(),re.M).group(1).split(); R(["tp %s %s %s"%tuple(fin[:3]),"wait 1.5"]); print("\n".join(x[:230] for x in log(p,"Replay (props|sounds|bodies|actors): the run|finished|xception|rror")))

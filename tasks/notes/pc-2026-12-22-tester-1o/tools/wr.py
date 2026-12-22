from wt import *
import subprocess
H=lambda: re.findall(r"\] (\d+)",R([q.HELD]))
def info(l):
    t=R(["get %s Stats.UseRebreather"%LP,"get %s Stats.RebreatherIsEquipped"%LP,"call %s Inventory.AmountOf 143 false"%LP,"get static:Cheats GodMode"]); print("%-22s held %s rebr %s pos %s"%(l,H(),re.findall(r"(?:= |returned )(\w+)",t),P()),flush=True)
def put():
    R(["call %s Inventory.AddItem 143 1 true false null"%LP] if "returned 0" in R(["call %s Inventory.AmountOf 143 true"%LP]) else ["echo x"]); 
    t=R(["call %s Inventory.StashLeftHand"%LP,"call %s Inventory.Equip 56 false"%LP,"call %s Inventory.Equip 143 false"%LP,"wait 1.5"]); print(re.findall(r"returned \w+|rror.*",t))
ns=[]; p=pos()
def sh(n): n=TAG+n; S(n,w=960,wait=.05); ns.append(n)
for i,h in enumerate([float(a) for a in sys.argv[1:]]):
    TAG="wr%d"%i; put(); info("before"); sh("-b"); p=pos()
    key(F2); time.sleep(.6); R(["select zzt73","tab practice","wait .4"]); has_watch() or ck(700,207); time.sleep(.4); assert has_watch(); sh("-pick"); ck(800,510)
    t0=time.time()
    if h>1:
        while not log(p,"Replay camera: on") and time.time()-t0<20: time.sleep(.1)
    time.sleep(h); 
    if h>1: info("watching"); sh("-w")
    key(ESC); 
    for d in (.5,2): time.sleep(d); info("after ESC +%s"%d)
    sh("-e"); L(p,"|and|worn")
    if OPEN()=="True": key(F2); time.sleep(.4)
    sh("-c")
subprocess.run([sys.executable,"sh.py","wr_all","5","380"]+ns)

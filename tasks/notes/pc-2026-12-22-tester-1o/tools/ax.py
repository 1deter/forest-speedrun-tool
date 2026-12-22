"""helpers for the enemy replay: live() enemies count / hidden / moving, watch119(row), leave ways"""
from wt import *
import act,subprocess,math
CL="static:ForestOverlay.Game.LiveEnemies"
H=lambda: re.findall(r"\] (\d+)",R([q.HELD]))
AC="static:TheForest.Utils.Scene MutantControler.activeCannibals"
def poss(n): return [tuple(float(v) for v in m.split(",")) for m in re.findall(r"= \(([^)]*)\)",R(["get %s[%d].transform.position"%(AC,i) for i in range(n)]))]
def live(l,dt=1.5):
    n=int(re.search(r"Count = (\d+)",R(["get %s.Count"%AC])).group(1)); a=poss(n); time.sleep(dt); b=poss(n); me=[float(v) for v in P().strip("()").split(",")]
    mv=sum(1 for x,y in zip(a,b) if math.dist(x,y)>.05); near=sum(1 for x in b if math.dist(x,me)<40)
    print("%-26s live %d near %d moving %d of %d | held %s god %s pos %s"%(l,n,near,mv,len(b),H(),G("static:Cheats GodMode"),P()),flush=True)
def spear(): R(["call %s Inventory.StashLeftHand"%LP,"call %s Inventory.Equip 56 false"%LP,"wait 1"])
def rec(spot,sec,back="tp 428 79 -4"):
    p=pos(); R(["set static:Cheats GodMode true","select "+spot,"restart "+spot,"wait 2"]); key("11",.2); time.sleep(sec); S("rec",w=960); R([back,"wait 2"]); print("\n".join(x[:200] for x in log(p,"actor|finished|xception")))
def start(spot,row,hold,wait=True):
    """opens the menu, picks the spot's run in TIMES, clicks WATCH"""
    p=pos(); key(F2); time.sleep(.5); R(["select "+spot,"tab practice","wait .4"]); has_watch() or ck(700,row); time.sleep(.3)
    if not has_watch(): S("nowatch",w=960); raise SystemExit("no WATCH")
    ck(800,510); t0=time.time()
    while wait and not log(p,"Replay camera: on") and time.time()-t0<25: time.sleep(.1)
    time.sleep(hold); return p

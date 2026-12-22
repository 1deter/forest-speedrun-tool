"""lt.py: the lighter run (T-1183 step 8): 45 s, out, away, out again; window grabs beside the run's clock"""
from bw import *
SPOT="zzl"; TM="BepInEx_Manager OverlayPlugin._host._modules[practicerun]._timer.Run.Clock"
def fin(spot):
    for f in os.listdir(os.path.join(os.path.dirname(q.DIR),"segments")):
        b=open(os.path.join(os.path.dirname(q.DIR),"segments",f),encoding="utf-8").read()
        m=re.search(r"id +?= %s\n.*?end += zone (\S+) (\S+) (\S+)"%spot,b,re.S)
        if m and "zz" in f: R(["tp %s %s %s"%m.groups(),"wait 1.5"]); return
def rec(spot,acts,tag,settle=2.5):
    R(["set static:Cheats GodMode true","select "+spot,"restart "+spot,"wait %s"%settle]); centre(); p=os.path.getsize(q.LOG); g=Grab(); t0=time.time(); 
    for at,f in acts:
        time.sleep(max(0,t0+at-time.time())); f(); print("%.2f"%(time.time()-t0),end=" ")
    g.end(tag,t0); fin(spot); print("\n".join(x[:260] for x in log(p,"Replay (props|sounds|actors): the run|finished|Held|xception|rror"))); return p
if __name__=="__main__":
    K=lambda c,h=.08:(lambda:key(c,h))
    rec("zzl",[(0,K("11",.3)),(.6,lambda:R(["call %s Inventory.Equip 80 false"%LP])),(2.5,K("10")),(12,K("1F",.6)),(35,K("10")),(37.5,K("10")),(40,K("11",.4)),(43,K("1F",.2))],"lt")

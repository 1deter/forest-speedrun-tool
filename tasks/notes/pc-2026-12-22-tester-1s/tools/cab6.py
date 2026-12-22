"""cab3.py: WATCH the cabin bomb with god mode off, forced off again right before each blast"""
from cab import *
from bw import *
from gm import god
R(["set static:Cheats GodMode false","select zzcab","restart zzcab","wait 2.5"]); print("start",hp(),bld())
p=won("zzcab"); R(["wait .3","set static:Cheats GodMode false","wait .2"]); print("watching",hp()); ns=[]
def seek(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v)])
for k in range(3):
    R(["set %s.Paused true"%CK]); seek(2.6); time.sleep(.2); R(["set static:Cheats GodMode false","set %s Stats.Health 60"%LP,"set %s Stats.HealthTarget 60"%LP,"set %s.Paused false"%CK]); a=hp()
    time.sleep(1); 
    if k==0: S("cw0",w=640,wait=0); ns.append("cw0")
    print("blast",k,"T",G(CK+".T"),"before",a,"after",hp(),bld())
S("cw1",w=640); print("roots",re.findall(r"ForestOverlay_(?:Prop|Blast)[^ ]*",R(["roots"]))); time.sleep(3); key(ESC); time.sleep(1.5); print("after ESC",hp(),bld()); S("cw2",w=640)
print("roots",re.findall(r"ForestOverlay_(?:Prop|Blast|Snd|Sound)[^ ]*",R(["roots"]))); print("\n".join(x[:300] for x in log(p,"Replay (props|sounds|camera)|xception|rror|[Gg]od")))

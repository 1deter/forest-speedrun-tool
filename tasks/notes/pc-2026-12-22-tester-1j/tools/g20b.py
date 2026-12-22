from z import *
import z; z.PRE="g2b"
from mk import mk
GM="static:Cheats GodMode"
g=lambda l:print("%-26s god %s noclip %s pos %s"%(l,G(GM),isOn(),P()))
R(["set static:Cheats GodMode false","tp 428 78.48 -4","wait 2"]); g("base")
i=mk("t1base",[],None); print(i); open("SPOT","w").write(i)
p=os.path.getsize(q.LOG)
key("4A"); time.sleep(.6); g("in flight"); R(["restart "+i,"wait 3"]); g("after quick load")
key("4A"); time.sleep(.6); g("flight again"); key("4A"); time.sleep(.8); g("noclip key off"); 
key("4A"); time.sleep(.5); print(R(["capture t1fly"])[-400:]); g("flight, captured")
t=R(["restore t1fly","wait 4"]); g("after restore of a state saved in flight"); st("r")
dn("11"); time.sleep(.6); up("11"); g("W pressed")
print("\n".join(log(p,"god mode|Noclip: o|xception|GodMode")))

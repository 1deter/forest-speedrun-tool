from k4 import *
dll9(); print(on_()); a=QT("door_rep","Door","80"); print(a[:3500])
R_("call %s %s.ToggleReplayCamera"%(P,M),"wait .8","tp 650 95.1 -693 0","wait 1.5"); a=QT("door_live","Door","80"); print("LIVE",len(a)); print("\n".join(l[:420] for l in a.split("\n") if "GAME" not in l or "act True" in l)[:4500]); print(Q("Mats"))

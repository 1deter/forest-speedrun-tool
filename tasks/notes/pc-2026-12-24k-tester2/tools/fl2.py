import sys; sys.argv=["x"]
from c1 import *
ID="e2e-seamE"; dll(); dll5(); f=Path("C:/ForestCopies/t63/e")
R_("restart "+ID,"wait .6",timeout=60); watch(); R_(*to(37.5,"false"),F+"Rec %s/repf.txt 0.2"%f.as_posix(),"wait 3"); r=R_(F+"Flames")[0]; print(r.lines); R_("wait 4",F+"Stop")
R_("call %s %s.ToggleReplayCamera"%(P,M),"wait .1"); r=R_(F+"Flames","wait 1",F+"Flames"); print(r[0].lines,r[2].lines)

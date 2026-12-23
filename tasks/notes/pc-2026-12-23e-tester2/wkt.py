import sys
from wk import *
g=[("get #%s WallDefensiveGate._target1.localEulerAngles"%h) for h in re.findall(r"#(-?\d+)",val(q(["type WallDefensiveGate 90"])))]
wk(sys.argv[1],sys.argv[2],["tp 640 95.6 -706 0 0","wait .5"] if len(sys.argv)<4 else [],A=g+["get Ghost_LogHolder(Clone)/Trigger Craft_Structure._presentIngredients[0]._amount"],cols=5,w=390)

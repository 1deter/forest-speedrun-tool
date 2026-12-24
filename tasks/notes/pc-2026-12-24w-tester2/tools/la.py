import sys; sys.argv=["x","none"]
from lib import *
if not e2e.in_game(G): pass
e2e.to_title(t); e2e.load_slot(t,5); print("loaded", G.run("get static:UnityEngine.Time maximumDeltaTime")[0].lines)

import sys,time; sys.argv=["x"]
from lib import *
t0=time.time()
def c(a):
    try: return str(G.call("game",{"action":a}))[-300:]
    except Exception as x: return "FAIL "+str(x)[-300:]
r=c("launch"); print(r,round(time.time()-t0))
if "FAIL" not in r:
    G.run("shot title"); shots(Path("C:/ForestCopies/t70"),["title"]); print("up",round(time.time()-t0))

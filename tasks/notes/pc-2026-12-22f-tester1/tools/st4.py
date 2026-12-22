"""st4.py go|kept <case>: T-1063 step 4"""
from tl import *
import tl
K="BepInEx_Manager OverlayPlugin._host._modules[practice]._current.KeepLoaded "
h=["go "+s] if sys.argv[1]=="go" else ["call "+PR+" "+s]
if sys.argv[1]=="kept": q.bridge(["restart "+s,"wait 1","set "+K+"true","restart "+s,"wait 1"])
try: run("new-"+sys.argv[1],sys.argv[2:],h,n=12)
finally:
    q.bridge(["set "+K+"false"])
p=q.log_since(max(0,os.path.getsize(q.LOG)-90000))
for l in p.splitlines():
    if re.search(r"^\S+\s*:ForestOverlay\] (?:Teleport to|Restart '[^']*': kept loaded - no)",l) : print("log",l[24:260])

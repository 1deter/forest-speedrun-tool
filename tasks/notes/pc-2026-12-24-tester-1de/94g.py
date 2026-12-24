from b import *
import importlib; g=importlib.import_module("94b"); LPT="call static:TheForest.Utils.LocalPlayer Inventory.TogglePauseMenu"; AB="call BepInEx_Manager OverlayPlugin._host._modules[runtimer].AbortRun"
def nx(): R([AB,"wait .5",LPT,"wait 1"])
def brief(): print("\n".join(l[:190] for l in log(p0,r"new game start \(|pick -|attempt \d+ started|ot done|xception")))
nx(); B("run any% peaceful ",enter=False); R([CL+"._s.Move 1","wait .2"]); sh("s0"); shut()
p0=pos()
import io,contextlib
for l,n in (("run any% sinkhole","s1"),("run any%","s2")):
    with contextlib.redirect_stdout(io.StringIO()): g.go(l,n)
    if n=="s1": nx()
brief(); print(P()); sheet("S",["s0","s11","s21"],c=3,w=600)

"""gpfull.py <tag> <blueprint> <case...>: one Full load per case, started by the bridge's restart (BridgeRestart).
cases: out = blueprint in the hands (from a Quick load), none = put away first (base spot), again = straight after the last Full load.
Every log line from the load to 5 s after 'held the player' goes to ../notes/full-<tag>-<blueprint>-<case>.txt"""
from gp import *
import time
tag,bp=sys.argv[1:3]; s=open("GP_"+bp).read(); C="BepInEx_Manager OverlayPlugin._host._modules[practice]._current"; B=open("BASE").read()
E=["get static:TheForest.Utils.LocalPlayer Create"]+["get %s Create.%s"%(LP,x) for x in("CreateMode","_currentBlueprint","_currentGhost")]+["call BepInEx_Manager OverlayPlugin._host._modules[savestates]._bridge.HeldIds"]
flat=lambda t:" ".join(re.findall(r"(?m)^(?:Create\S* = .*|  \[\d\] \d+|HeldIds.*|error.*)$",t)).replace("TheForest.Buildings.Creation.","")
for n,c in enumerate(sys.argv[3:],1):
    if c=="out": q.bridge(["restart "+s,"wait 0.8"])
    if c=="none": q.bridge(["restart "+B,"wait 0.8"])
    if c!="again": q.bridge(["select "+s,"wait .2"])
    q.bridge(["set %s.StartRestoreWithLoad true"%C]); a=flat(q.bridge(E)); p=os.path.getsize(q.LOG)
    t=q.bridge(["restart "+s,"wait 0.5"]+E+rd()+["wait 5.5"]+E+rd()+["shot full-%s-%s-%d"%(tag,bp,n)],150); L=q.log_since(p)
    h=re.sub(r"\r","","== case %s, started over the bridge (restart), spot %s\nbefore: %s\n0.5 s after: %s | %s\n--- log\n%s"%(c,bp,a,flat(t.split("wait 5.5")[0]),show(t.split("wait 5.5")[0]),L))
    open("../notes/full-%s-%s-%d-%s.txt"%(tag,bp,n,c),"w",encoding="utf-8").write(h)
    print("==",tag,bp,c,"\n  before",a[:260],"\n  0.5 s",flat(t.split("wait 5.5")[0])[:300],show(t.split("wait 5.5")[0]),"\n  log",re.findall(r"after the load: (blueprint[^\r\n]{0,60})",L),"in place" if "in place: done" in L else "loaded","Exceptions",L.count("Exception"),flush=True)
q.bridge(["set %s.StartRestoreWithLoad false"%C])

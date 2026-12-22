"""gp4.py: T-1067 step 3, a Full load of both spots; and step 5 with the book key"""
from gp import *
C="BepInEx_Manager OverlayPlugin._host._modules[practice]._current"
for bp in("LeafShelter","WallEx"):
    s=open("GP_"+bp).read(); p=os.path.getsize(q.LOG)
    q.bridge(["select "+s,"wait .2","set %s.StartRestoreWithLoad true"%C])
    t=q.bridge(["restart "+s,"wait 0.2"]+rd()+["echo S","wait 1"]+rd()+["shot gp-full-"+bp,"set %s.StartRestoreWithLoad false"%C],120); a,b=re.split("(?m)^S$",t,maxsplit=1)
    print(bp,"full load, 0.2 s",show(a),"\n   1 s",show(b),[l[24:200] for l in q.log_since(p).splitlines() if "load" in l.lower() and "estor" in l][:2])
t=q.bridge(["restart "+open("GP_LeafShelter").read(),"wait 0.8","press SurvivalBook 3","wait 2"]+rd()+["shot gp-bookkey","press SurvivalBook 3","wait 1.5"]+rd()+["shot gp-bookkey2"]); print("book key",show(t))

"""gp3.py: T-1067 steps 1 (R turns, E places), 4 (none), 5 (book, another page)"""
from gp import *
s=open("GP_LeafShelter").read(); G="get %s Create._currentGhost.transform.eulerAngles"%LP
t=q.bridge(["restart "+s,"wait 0.6",G,"hold Rotate 0.4","axis Rotate 1 0.4","wait 0.5",G,"shot gp-turned","press Build 5","press Take 5","wait 0.6"]+rd()+["find LeafShelter 12 max=4","input seen","shot gp-placed"])
print("turn / place:",re.findall(r"eulerAngles = (\([^)]*\))|(error[^\n]*)",t)); print(show("\n".join(t.splitlines()))[-220:]); print([l for l in t.splitlines() if l.startswith("#")][:4]); print([l[:700] for l in t.splitlines() if "Rotate" in l][-2:])
b=open("BASE").read()
t=q.bridge(["restart "+s,"wait 0.8","call %s Create.CancelPlace"%LP,"wait 0.4"]+rd()+["restart "+b,"wait 0.2","echo S"]+rd()+["wait .8"]+rd()+["shot gp-none"]); print("step 4:",show(t))
t=q.bridge(["restart "+s,"wait 0.8","call %s Create.OpenBook"%LP,"wait 1.5"]+rd()+["shot gp-book","call %s Create.CreateBuilding Fire"%LP,"call %s Create.CloseTheBook false"%LP,"wait 1.2"]+rd()+["shot gp-other"]); print("step 5:",show(t),re.findall("error[^\n]*",t))

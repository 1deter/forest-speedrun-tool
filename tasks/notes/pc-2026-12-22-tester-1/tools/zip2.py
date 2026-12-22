"""zip2.py: gates out (far one low), build, grab"""
from stag import *
R=lambda c,t=40:q.bridge(c,t); G="#-1351656"
t=R(["tp 428 78.48 -4","wait .3","set %s ZiplineArchitect._gate1.transform.parent null"%G,"set %s ZiplineArchitect._gate1.transform.position 340,79,-90"%G,"set %s ZiplineArchitect._gate2.transform.parent null"%G,"set %s ZiplineArchitect._gate2.transform.position 428,88,-4"%G,"wait 0.5","call %s Create.PlaceGhost false"%LP,"wait 0.6","type Craft_Structure 200"])
print(t[-900:]); h=re.search(r"(#-?\d+)  \S*Zipline\S*",t)
if h:
    t=R(["call %s Craft_Structure.Build"%h.group(1),"wait 1","type activateZipLine 300","shot zip-built"]); print(t[-900:])

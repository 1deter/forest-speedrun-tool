"""ghost.py <tag>: E / R prompts beside a blueprint ghost before a capture and after two restarts; again with andromeda bridge"""
import quick as q,re,sys
from mk import mk
t=sys.argv[1]; LP="static:TheForest.Utils.LocalPlayer"; out=open("../notes/ghost-prompts.txt","a",encoding="utf-8")
def say(s): print(s,flush=True); out.write(s+"\n")
def icons():
    v=re.findall(r"(?m)^\S.* = (\S+)",q.bridge(["get static:Scene HudGui.%s.activeSelf"%k for k in ("PlaceIcon","RotateIcon")]+["get %s Create.CreateMode"%LP]))
    return "place icon %s, rotate icon %s, create mode %s"%tuple((v+["?"]*3)[:3])
q.bridge(["set static:Cheats GodMode true","tp 428 78.48 -4","wait 5","call %s Inventory.Equip 80 false"%LP,"wait 1.5","call %s Inventory.Equip 48 false"%LP,"wait 1.5"])
q.bridge(["call %s Create.OpenBook"%LP,"wait 2","call %s Create.CreateBuilding LeafShelter"%LP,"call %s Create.CloseTheBook false"%LP,"wait 1.5","shot gh-%s-0"%t,"wait 0.3"]); say(t+" before the capture: "+icons())
s=mk("t1-ghost",[],None)
for i in (1,2): q.bridge(["restart "+s,"wait 3","shot gh-%s-%d"%(t,i),"wait 0.3"]); say("%s restart %d, 3 s on: %s"%(t,i,icons()))

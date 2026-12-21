import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q, hands2 as h
from mk import mk
h.out=open(sys.argv[1],"a",encoding="utf-8"); LP=h.LP; w=h.w; eq=h.eq
AWAY="call %s Inventory.StashEquipedWeapon false"%LP; AWAYL="call %s Inventory.StashLeftHand"%LP
e=mk("yv-empty",[AWAY,w(1),AWAYL,w(2.5)]); print("empty",e)
h.case("empty at capture: restart from empty",["restart "+e])
h.case("empty at capture: restart with axe out",["restart "+e,w(3),eq(80),w(2),"restart "+e])
h.case("empty at capture: axe pulled out 0.5 s after the end of the restore",["restart "+e,w(0.5),eq(80)])
b=mk("yv-book",["call %s Create.OpenBook"%LP,w(2)]); print("book",b)
for i in range(3): h.case("book open at capture, restart #%d"%(i+1),["restart "+b])
q.bridge(["shot pr107-bookcap","wait 1"])
h.case("book open at capture, restart from closed book",["restart "+h.SP,w(3),"restart "+b])
q.bridge(["shot pr107-bookcap2","wait 1","restart "+h.SP])

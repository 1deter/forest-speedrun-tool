import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q, hands2 as h
from mk import mk
h.out=open(sys.argv[1],"a",encoding="utf-8"); LP=h.LP; w=h.w; eq=h.eq
GH="get %s Create.CreateMode"%LP
e=mk("yv-bp",["call %s Create.CreateBuilding HouseSmall"%LP,w(2),GH,"shot pr107-bp0"]); print("blueprint",e)
for i in range(2): h.case("mid-blueprint capture, restart #%d"%(i+1),["restart "+e])
print(q.bridge([GH,"shot pr107-bp1","call %s Create.CancelPlace"%LP,w(2),q.HELD,GH]))
l=mk("yv-logs",["call %s Inventory.Logs.Lift"%LP,w(1.5),"get %s Inventory.Logs.Amount"%LP,"shot pr107-logs0"]); print("logs",l)
A="get %s Inventory.Logs.Amount"%LP
h.case("logs carried at capture, restart",["restart "+l]); print(q.bridge([A,"shot pr107-logs1"]))
h.case("logs carried at capture, restart from axe spot",["restart "+h.SP,w(2),"restart "+l]); print(q.bridge([A,"shot pr107-logs2","restart "+h.SP]))

import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q, hands2 as h
from mk import mk
h.out=open(r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\fervent-wing-232a50\tasks\notes\pc-2026-12-22\pr107-e10a144b-hands.txt","a",encoding="utf-8"); w=h.w
for d in (.1,.3): h.case("axe+lighter out, stick pressed %.2f s into the restore"%d,["restart "+h.SP,w(3),h.go(h.SP),w(d),h.eq(57)],20)
q.bridge(["restart "+h.SP,w(2)]); b=mk("l4-book",["call %s Create.OpenBook"%h.LP,w(2)],None); open("BOOK","w").write(b)
for i in range(2): h.case("book open at capture, restart #%d"%(i+1),["restart "+b,w(2)],15)

import sys,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q, hands2 as h
h.out=open(sys.argv[1],"a",encoding="utf-8"); w=h.w; B="s-35b3c1d1ffe5"
h.case("clean restart",["restart "+h.SP,w(3),"restart "+h.SP],20)
for d in (.1,.3): h.case("axe+lighter out, stick pressed %.2f s into the restore"%d,["restart "+h.SP,w(3),h.go(h.SP),w(d),h.eq(57)],30)
for i in range(2): h.case("book open at capture, restart #%d"%(i+1),["restart "+B],20)

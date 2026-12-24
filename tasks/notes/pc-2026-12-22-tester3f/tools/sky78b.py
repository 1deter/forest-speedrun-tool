"""sky78b.py: steps 7 and 8 again, the cave run ended through its box; then the player's own lights at night"""
import recx,wp,re
I=["call static:RD%sTr Info"%wp.N,"W.Wx"]
recx.show(recx.rec("cavewet",["axis Vertical 1 0.3","wait 1","W.Rain Heavy","wait 2.5"]+I+["W.Rain off","wait 0.5","tp 1282 -20 630 180","wait 0.3","tp 1282 -20 608 180","wait 2"],"s-51a000000004",timeout=50),("Info","Wx"))
r=wp.go("\n".join(["R.Stop","R.Watch C:/ForestCopies/x3/runs/cavewet.run s-51a000000004","wait 4","R.View FirstPerson","W.Pa true","R.Seek 3.4","wait 1","W.St","W.Wx","shot cw1","R.Stop","wait 1","W.Tod 60","R.Watch C:/ForestCopies/x3/runs/na1.run s-51a000000003","wait 4","W.St","shot cw2","R.Stop","wait 1","W.St","W.Tod 150","wait 2","type Light 4 max=12","shot cw3","W.Tod 60"]),60,True)
recx.show(r,("Wx","St","Watch","Light"))

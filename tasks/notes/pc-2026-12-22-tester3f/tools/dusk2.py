"""dusk2.py rec|watch <t,...>: a 26 s run over dusk (clock from 84, 12 times as fast) with heavy rain from 4 to 20 s; WATCH it by day, ESC. Step 6 of T-1212 with rain that shows"""
import sys,recx,wp
A="static:TheForestAtmosphere Instance.GameTimeScale"; I=["call static:RD%sTr Info"%wp.N,"W.Sky","W.Wx"]
if sys.argv[1]=="rec":
    L=["W.Tod 84","axis Vertical 1 0.6","wait 2"]+I+["shot dn0","set %s 12"%A,"wait 1","W.Rain Heavy"]
    for i in(1,2,3): L+=["wait 5"]+I+["shot dn%d"%i]
    L+=["wait 1","W.Rain off","wait 3.5"]+I+["shot dn4","set %s 1"%A,"tp 650 96 -664 0","wait 1.5"]
    recx.show(recx.rec("dusk2",L),("Info","Sky","Wx"))
else:
    T=[float(t) for t in sys.argv[2].split(",")]
    L=["R.Stop","W.Rain off","W.Tod 60","wait 1.5","W.Sky","W.Wx","shot dw_before","R.Watch C:/ForestCopies/x3/runs/dusk2.run s-51a000000003","wait 3","R.View FirstPerson"]
    for i,t in enumerate(T): L+=["R.Seek %s"%(t-2.5 if t>3 else t-1),"wait %s"%(2.5 if t>3 else 1),"W.St","W.Sky","W.Wx","shot dw%d"%i]
    L+=["R.Stop","wait 1","W.St","W.Sky","W.Wx","shot dw_after"]
    recx.show(wp.go("\n".join(L),110,True),("St","Sky","Wx"))

"""rain2.py rec|watch: a 26 s run, heavy rain 6 to 20 s; then WATCH it under a clear sky at another hour, the same seconds, ESC"""
import sys,recx,wp
I=["call static:RD%sTr Info"%wp.N,"W.Sky","W.Wx"]
if sys.argv[1]=="rec":
    L=["call static:TheForest.Utils.LocalPlayer.CamRotator","W.Tod 340"][1:]+["axis Vertical 1 0.6","wait 3"]+I+["shot rn0","wait 1.5","W.Rain Heavy","wait 6"]+I+["shot rn1","wait 6"]+I+["shot rn2","wait 1","W.Rain off","wait 4"]+I+["shot rn3","tp 650 96 -664 0","wait 2"]
    recx.show(recx.rec("rain2",L),("Info","Sky","Wx"))
else:
    T=sys.argv[2].split(",")   # seconds of rn0..rn3
    L=["R.Stop","W.Rain off","W.Tod 60","wait 2","W.Sky","W.Wx","shot rw_before","R.Watch C:/ForestCopies/x3/runs/rain2.run s-51a000000003","wait 3","R.View FirstPerson"]
    for i,t in enumerate(T): L+=["R.Seek %s"%(float(t)-3 if i in(1,2) else float(t)-1),"wait %s"%(3 if i in(1,2) else 1),"W.St","W.Sky","W.Wx","shot rw%d"%i]
    L+=["R.Stop","wait 1","W.St","W.Sky","W.Wx","shot rw_after"]
    recx.show(wp.go("\n".join(L),110,True),("St","Sky","Wx"))

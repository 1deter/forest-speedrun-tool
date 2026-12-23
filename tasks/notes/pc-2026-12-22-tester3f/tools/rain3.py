"""rain3.py: records 16 s at TOD 78 with heavy rain 4 to 14 s, then WATCHes it: five shots each, dry and wet, live and replay; streaks counted from what is in one shot only"""
import recx,wp
from PIL import Image
import statistics
B=r"C:\ForestCopies\3\BepInEx\config\ForestOverlay\bridge"
S=lambda p:sum([["shot %s%d"%(p,i),"wait 0.15"] for i in range(5)],[])
I=["call static:RD%sTr Info"%wp.N]
r=recx.rec("rain3",["W.Tod 78","axis Vertical 1 0.4","wait 1.5"]+I+S("ra")+["wait 0.3","W.Rain Heavy","wait 4"]+I+S("rb")+["wait 0.5","W.Rain off","wait 1","tp 650 96 -664 0","wait 1.5"])
recx.show(r,("Info",))
recx.show(wp.go("\n".join(["R.Stop","W.Rain off","W.Tod 78","wait 1","R.Watch C:/ForestCopies/x3/runs/rain3.run s-51a000000003","wait 3","R.View FirstPerson","R.Seek 1.5","wait 0.2","W.Wx"]+S("rc")+["R.Seek 6.5","wait 2.5","W.Wx"]+S("rd")+["W.St","R.Stop","wait 1","W.Wx"]),80,True),("Wx","St"))
def streaks(p):
    I=[Image.open(B+"\\%s%d.png"%(p,i)).convert("L").crop((300,80,1000,360)) for i in range(5)]; W,H=I[0].size; D=[list(i.getdata()) for i in I]; n=0; out=Image.new("L",(W,H))
    hit=[0]*(W*H)
    for k in range(W*H):
        v=sorted(d[k] for d in D)
        if v[4]-v[2]>12: hit[k]=255
    out.putdata(hit)
    # runs of 6+ pixels straight down
    for x in range(W):
        c=0
        for y in range(H):
            if hit[y*W+x]: c+=1
            else:
                if 6<=c<=80: n+=1
                c=0
    out.save("../out/st_%s.png"%p); return n
for p,t in(("ra","live dry"),("rb","live rain"),("rc","replay dry"),("rd","replay rain")): print(t,"vertical streaks",streaks(p))

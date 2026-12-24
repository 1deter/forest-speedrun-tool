"""zf.py rec|see: how far off do plants still come in for a replay: stops 400, 800, 1200, 1600 m and the sea bed, plants near the camera in the run and in the replay after a fresh load"""
import sys; W_=sys.argv[1]; sys.argv=["z5","x"]
from z5 import *
import json
z("call static:System.Reflection.Assembly LoadFrom "+O+"/../mp/zr/out/Zr1.dll","set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,show=False)
near_=lambda x,zz: int(re.search(r"pool near (\d+)",z("call static:Zr1 Left %s %s 80"%(x,zz),show=False)).group(1))
gy=lambda x,y:float(re.search(r"returned (-?[\d.]+)",R(["call static:Zr1 Gy %s %s"%(x,y)])).group(1))
ST=[(250,-693),(-150,-693),(-550,-693),(-950,-693),(330,1405)]
if W_=="rec":
    open(os.path.join(SEG,"zz-off.txt"),"w").write("[segment]\nid       = zzo\nname     = zzo\ncategory = zz\nspawn    = 650 95.05 -693 270 0\nstart    = box 650 95 -693 3 60 3\nend      = box 600 95 -693 3 200 30\n"); R(["call %s.Reload"%PR,"go zzo","wait 3","select zzo"]); m=mark()
    ys=[gy(*s)+2.4 for s in ST]; z("call static:Zp1 Go 635 -693 20",show=False); R(["wait 1"]); out=[]
    for (x,zz),y in zip(ST,ys): R(["tp %s %.1f %s 90"%(x,y,zz),"wait 4"]); T=G(M+"._timer.Run.Recorder.Elapsed"); out.append([x,zz,float(T),near_(x,zz)])
    R(["tp 635 95 -693 270","wait .7"]); z("call static:Zp1 Go 597 -693 20",show=False); time.sleep(3.5); since(m,"finished|aborted"); json.dump(out,open("zf.json","w")); print(out)
else:
    R(["go zzo","wait 3","select zzo"]); print("before",[near_(a,b) for a,b in ST]); watch()
    for x,zz,T,n in json.load(open("zf.json")):
        seek(T-2.5); play(); time.sleep(2.3); c=[float(v) for v in re.findall(r"-?[\d.]+",G("camera Transform.position"))][:3]; print("stop",x,zz,"%d m off"%(((x-650)**2+(zz+693)**2)**.5),"in run",n,"in replay",near_(x,zz),"cam",[round(v) for v in c])
    esc()

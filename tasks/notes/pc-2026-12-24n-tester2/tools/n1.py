import sys; W=sys.argv[1]
from z import *
ST=[(250,-693),(-150,-693),(-550,-693),(-950,-693)]
I="zzf"
if W=="rec":
    if I not in SEGF.read_text(): spot(I,"650 95.05 -693 270 0","650 95 -693 3 60 3","600 95 -693 3 200 30")
    ys=[gy(*s)+2.4 for s in ST]; m=mark(); R("restart "+I,"waitidle 30","wait 1","tab close",timeout=60); go(635,-693,20); R("wait 1"); out=[]
    for i,((x,zz),y) in enumerate(zip(ST,ys)):
        T0=rt(); R("tp %s %.1f %s 90"%(x,y,zz)); time.sleep(8); ts=rt(); R("shot F%d_run"%i); out.append([x,zz,T0,ts]); print(x,zz,"%.1f %.1f"%(T0,ts),pos(),flush=True); time.sleep(1.5)
    R("tp 635 95 -693 270","wait .7"); go(597,-693,20); time.sleep(3.5); since(m,"finished|aborted|xception"); json.dump(out,open("F.json","w")); shot(*["F%d_run"%i for i in range(4)])
else:
    F=json.load(open("F.json")); m=mark(); R("go "+I,"wait 3","select "+I,"tab close"); cmpbest("Last"); watch()
    at_t([f[3] for f in F],["F%d_rep"%i for i in range(4)],pre=9); esc(); time.sleep(1); since(m)
    n=[a%i for i in range(4) for a in ("F%d_run","F%d_rep")]; shot(*n[1::2]); sheet(n,"F.jpg",w=900)

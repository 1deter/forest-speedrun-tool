"""zg.py rec|on|off: T-2010 step 2, stops of 12 s; plants (Left) and Looks 2, 5, 10 s after each jump"""
import sys; W_=sys.argv[1]; sys.argv=["z5","x"]
from z5 import *
import json
Z=O+"/../z10"
ST=[(250,-693),(-150,-693),(-550,-693),(-950,-693),(330,1405)]
gy=lambda x,y:float(re.search(r"returned (-?[\d.]+)",R(["call static:Zr1 Gy %s %s"%(x,y)])).group(1))
def look(x,zz,tag):
    a=z("call static:Zs1 Left %s %s 80"%(x,zz),"call static:Zt1 Looks %s/%s.txt %s %s 80"%(Z,tag,x,zz),show=False)
    n=re.search(r"pool near (\d+)",a); l=re.search(r'Looks\(.*?returned "(.*?)"',a)
    return "plants %s | %s"%(n.group(1) if n else a[-200:],l.group(1) if l else a[-200:])
if W_=="rec":
    open(os.path.join(SEG,"zz-off.txt"),"w").write("[segment]\nid       = zzo\nname     = zzo\ncategory = zz\nspawn    = 650 95.05 -693 270 0\nstart    = box 650 95 -693 3 60 3\nend      = box 600 95 -693 3 200 30\n"); R(["call %s.Reload"%PR,"go zzo","wait 3","select zzo"]); m=mark()
    ys=[gy(*s)+2.4 for s in ST]; z("call static:Zp1 Go 635 -693 20",show=False); R(["wait 1"]); out=[]
    for i,((x,zz),y) in enumerate(zip(ST,ys)):
        T=float(G(M+"._timer.Run.Recorder.Elapsed")); R(["tp %s %.1f %s 90"%(x,y,zz)]); t=time.time(); out.append([x,zz,T]); r=[]
        for s in (2,5,10): time.sleep(max(0,t+s-time.time())); r.append(look(x,zz,"rec%d_%d"%(i,s)))
        R(["shot zg_rec%d"%i]); print("RUN",x,zz,"T %.1f"%T,G("player Transform.position")[-40:].strip()); [print("   ",s,q) for s,q in zip((2,5,10),r)]
        time.sleep(max(0,t+12-time.time()))
    R(["tp 635 95 -693 270","wait .7"]); z("call static:Zp1 Go 597 -693 20",show=False); time.sleep(3.5); since(m,"finished|aborted"); json.dump(out,open("zg.json","w"))
else:
    m=mark(); print(re.findall(r'returned ".*?"',z("call static:Zt1 Arm %s"%("true" if W_=="on" else "false"),show=False)))
    R(["go zzo","wait 3","select zzo"]); watch()
    for i,(x,zz,T) in enumerate(json.load(open("zg.json"))):
        seek(T-1.5); play()
        r=[]
        for s in (2,5,10):
            while float(re.search(r"= ([\d.]+)",G(M+"._clock.T") if "=" in G(M+"._clock.T") else "= "+G(M+"._clock.T")).group(1))<T+s: time.sleep(.1)
            r.append(look(x,zz,"%s%d_%d"%(W_,i,s)))
        R(["shot zg_%s%d"%(W_,i)]); print("REPLAY",W_,x,zz,"cam",G("camera Transform.position")[-40:].strip()); [print("   ",s,q) for s,q in zip((2,5,10),r)]
    esc(); time.sleep(1); print(re.findall(r'returned ".*?"',z("call static:Zt1 Arm %s"%("true" if W_=="on" else "false"),show=False)))
    for i,(x,zz,T) in enumerate(json.load(open("zg.json"))[3:4]): print("AFTER ESC",look(x,zz,W_+"_esc"))
    since(m)

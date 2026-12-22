"""s12w.py <spot letter> <view> <tag>: WATCH the newest run of zzh<letter> in that view, grabs on the run's clock"""
from lt import *
w,vw,tag=sys.argv[1:4]; sp="zzh"+w; p=won(sp); R(["call %s.SetView %s"%(PR,vw)]); g=Grab(); time.sleep(.6); v,t=clk()
fs=sorted(f for f in os.listdir(os.path.dirname(q.DIR)+r"\runs\%s"%sp) if ".run" in f); d=float(re.search(r"_([\d.]+)\.run",fs[-1]).group(1)); time.sleep(max(0,d-v+.3)); g.end(tag,t-v); key(ESC); time.sleep(1)
print("dur",d); print("\n".join(x[:230] for x in log(p,"Held|xception|rror|Body look|camera: (on|off)")))

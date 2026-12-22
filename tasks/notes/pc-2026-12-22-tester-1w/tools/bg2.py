"""bg2.py <f|w>: WATCH that run in first person with own hands empty, grabs on the run's clock"""
from lt import *
w=sys.argv[1]; sp="zzg"+w; R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload"]); p=won(sp); R(["call %s.SetView FirstPerson"%PR]); g=Grab(); time.sleep(.6); v,t=clk(); d=float(re.search(r"_([\d.]+)\.run",[f for f in os.listdir(os.path.dirname(q.DIR)+r"\runs\%s"%sp) if ".run" in f][0]).group(1)); time.sleep(d-v+.3); g.end("w"+w,t-v); key(ESC); time.sleep(1)
print("\n".join(x[:230] for x in log(p,"Held|xception|rror|camera: (on|off)")))

from wt import *
from pt import ftime
import act,subprocess
tag=sys.argv[1]; RES(1920,1080)
def rec(sec=30):
    p=pos(); R(["set static:Cheats GodMode true","select zzt119w","restart zzt119w","wait 2.5"]); key("11",.2); time.sleep(3); S(tag+"-rec",w=960); print(act.slots(20) if "119" in tag else ""); time.sleep(sec-4); R(["tp 428 79 -4","wait 2.5"]); print("\n".join(x[:200] for x in log(p,"actor|finished|xception")))
def w(k):
    R(["select zzt119w","tab practice","wait .6"]); has_watch() or ck(630,206); time.sleep(.3); assert has_watch(); p=pos(); ck(800,510); t0=time.time()
    while not log(p,"Replay camera: on") and time.time()-t0<30: time.sleep(.2)
    time.sleep(1.5); R(["set static:ForestOverlay.Game.FrameTimer SpikeMs 10","call static:ForestOverlay.Game.FrameTimer Spikes"]); a=ftime(7); S(tag+"-p%d"%k,w=960,wait=.05); b=ftime(7); key("39"); time.sleep(.4); S(tag+"-s%d"%k,w=960,wait=.05); c=ftime(6); print("playing",a,b,"paused",c)
    fr=R(["call static:ForestOverlay.Game.FrameTimer Spikes"]); print("spikes",fr[:900]); key(ESC); time.sleep(1.5); S(tag+"-e%d"%k,w=960); print("after",act.cannibals()[-80:].split("\n")[0]); print("standing",ftime(5)); print("\n".join(x[:230] for x in log(p,"Replay (actor|break|cam)|xception|frozen")))
if "rec" in sys.argv: rec()
for k in range(2): w(k); print("--")
subprocess.run([sys.executable,"sh.py",tag+"_all","3","760"]+[tag+"-"+x for x in(["rec"] if "rec" in sys.argv else [])+["p0","s0","e0","p1","s1","e1"]])

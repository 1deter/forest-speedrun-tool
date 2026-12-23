"""endc.py: ends the run at the Cave 5 door (its category ends on cave-enter)"""
from h import *; import math
def end(lab):
    p=os.path.getsize(q.LOG); y=float(re.findall(r"yaw (-?[\d.]+)",R(["player"]))[-1]); d=math.radians(104-y)
    t=R(["set player Transform.position 598.94,69.11,940.89","wait 3","axis Vertical %.3f 2.5"%math.cos(d),"axis Horizontal %.3f 2.5"%math.sin(d),"wait 2.7","press Take 5","wait 5","player"]); print(t.splitlines()[-5:-3])
    S("end_"+lab,None,500,.05); time.sleep(2.2)
    print("\n".join(x.split("] ",1)[-1][:520] for x in q.log_since(p).splitlines() if re.search("Replay runner|Run '.*finished in|Run memory|xception",x) and "Bridge #" not in x))
if __name__=="__main__": end(sys.argv[1])

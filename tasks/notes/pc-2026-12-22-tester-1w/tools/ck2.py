"""ck2.py: K only inside the replay (notice?); then PRACTICE > RESTART in the replay; a walking cave run in THIRD PERSON"""
from wt import *
from bw import *
import subprocess,asspot
N=[]; k=1920/1100.
def sh(n,w=640,wait=.05): S("c2_"+n,w=w,wait=wait); N.append("c2_"+n)
if OPEN()=="True": key(ESC); time.sleep(.4)
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
asspot.asspot("zzpw",r"..\runs\pan.run","zz-pan.txt","zzpan"); D=os.path.dirname(q.DIR); b=open(D+r"\segments\zz-zzpw.txt").read(); print(b[:60])
time.sleep(4); won("zzpw"); R(["call %s.SetView ThirdPerson"%PR]); d=re.search(r"duration\|([\d.]+)",open(r"..\runs\pan.run",encoding="utf-8").read()).group(1); print("dur",d)
R(["call %s.Seek 2"%CK]); key("25",.06); sh("K",wait=.25); print("on",G(PR+"._camOn"))
p=os.path.getsize(q.LOG)
for i in range(5): R(["call %s.Seek %.2f"%(CK,float(d)/7-.8)]); time.sleep(.6); sh("w%d"%i); print(i,[G(PR+"._orbit."+x) for x in("Pitch","Yaw")],G("ForestOverlay_ArmsReplica transform.position"))
key("3C"); time.sleep(.4); R(["tab practice","wait .3"]); sh("menu"); click(1012*k,585*k); time.sleep(1.3); sh("restarted"); print("after RESTART: on",G(PR+"._camOn"),"pos",P(),"menu open",OPEN()); print("\n".join(x[:150] for x in log(p,"Replay camera: off|Restart|armed|xception|rror")))
subprocess.run([sys.executable,"sh.py","c2_all","3","600"]+N)

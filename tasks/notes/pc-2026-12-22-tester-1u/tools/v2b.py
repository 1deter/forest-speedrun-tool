"""v2b.py: third person mouse + wheel (2), restart keys (3), SPACE at the end (4)"""
from lt import *
seek=lambda t:R(["call %s.Seek %.3f"%(CK,t-float(G(CK+".T")))])
OR=PR+"._orbit"; F7="41"; RK="13"
def orb(): return [G(OR+"."+k) for k in ("Pitch","Yaw","Distance")]
def wheel(n): 
    centre()
    for _ in range(abs(n)): I.mouse(0,0,120 if n>0 else -120,0x800); time.sleep(.04)
    time.sleep(.2)
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1.2)
# 3: keys while WATCH loads
R(["select zzcab"]); p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR]); 
for k in (RK,F7)*2: key(k,.03)
time.sleep(2); print("R/F7 while loading -> on",G(PR+"._camOn")); print("\n".join(x[:170] for x in log(p,"Replay camera|estart|new.game|Run mode"))); p=os.path.getsize(q.LOG)
R(["call %s.SetView ThirdPerson"%PR]); seek(5.5); R(["set %s.Paused true"%CK]); time.sleep(.4); S("w0",w=800); print("orbit",orb())
a=orb(); time.sleep(1); print("left alone",orb()==a)
move(12,30,0); time.sleep(.2); print("mouse",orb()); S("w1",w=800)
wheel(30); print("in",orb()); S("w2",w=800); wheel(-40); print("out",orb()); S("w3",w=800); wheel(12)
b=orb(); 
for k in (RK,F7): key(k)
time.sleep(1); print("R/F7 in replay -> on",G(PR+"._camOn"),"T",G(CK+".T"),log(p,"Replay camera: (off|on)|estart|Run mode"))
# 4
for v in ("FirstPerson","ThirdPerson","Free"):
    R(["call %s.SetView %s"%(PR,v),"set %s.Paused false"%CK]); seek(9.7); time.sleep(.8); e=G(CK+".T"); key("39",.03); c=[(G(CK+".T"),P_) for P_ in [G("camera Transform.position")]]; time.sleep(.35); c.append((G(CK+".T"),G("camera Transform.position"))); print(v,"end",e,"SPACE ->",c,"paused",G(CK+".Paused"))
key(ESC); time.sleep(1); print("ESC -> on",G(PR+"._camOn")); p=os.path.getsize(q.LOG); key(RK); time.sleep(2.5); S("w4",w=800); print("R after:",log(p,"estart|restore")[:3])

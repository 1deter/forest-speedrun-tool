"""w7.py: WATCH a run of 20 December on its own spot"""
from snw import *
sp="s-82bcc808d1c3"; R(["select "+sp,"restart "+sp,"wait 7"],60); p=os.path.getsize(q.LOG); R(["call %s.ToggleReplayCamera"%PR]); t0=time.time()
while not log(p,"Replay camera: on") and time.time()-t0<20: time.sleep(.1)
print(G(PR+"._camOn")); 
for i in range(3): S("w7%d"%i,w=640,wait=0); print(st()); time.sleep(3)
key(ESC); time.sleep(1.5); print(G(PR+"._camOn"),"\n".join(x[:260] for x in log(p,"Replay|Held|could not|xception|rror")))

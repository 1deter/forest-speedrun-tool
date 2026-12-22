"""fw.py: WATCH the burning run: loops and shots while on fire (5), just before and after the end (10.5, 14.5)"""
from snw import *
import asspot
asspot.asspot("zzbu",r"..\runs\burn2.run"); p=won("zzbu"); print(log(p,"comparison run"))
R(["call %s.SetView ThirdPerson"%PR])
for t in (5,10.5,12.5,14.5):
    time.sleep(max(0,t-clk()[0])); print(t,st()); S("fw%d"%int(t),w=640,wait=0)
key(ESC); time.sleep(1); print("\n".join(x[:250] for x in log(p,"Held|sounds|could not|xception|rror")))

"""dyw.py: WATCH the newest zzbm run in first person with grabs"""
from z import *
from bw import Grab,CK,PR,won,clk,STATE
if G(PR+"._camOn")=="True": key(ESC); time.sleep(1)
print(re.findall(r" = (.*?)  ",R(STATE))); R(["select "+sys.argv[1],"restart "+sys.argv[1],"wait 1.2"]); p=won(sys.argv[1]); assert log(p,"on - '%s'"%sys.argv[1]),"wrong spot playing"; print([x[:120] for x in log(p,"comparison run of")]); R(["call %s.SetView FirstPerson"%PR]); g=Grab(); time.sleep(.4); v,t=clk(); time.sleep(max(1,10-v)); g.end("dyR",t-v)
S("dy8",w=640,wait=.05); print("\n".join(x[:420] for x in log(p,"Replay (props|sounds)|xception|rror"))); key(ESC); time.sleep(.8); print(re.findall(r" = (.*?)  ",R(STATE)),G(PR+"._camOn")); S("dy9",w=640,wait=.05)

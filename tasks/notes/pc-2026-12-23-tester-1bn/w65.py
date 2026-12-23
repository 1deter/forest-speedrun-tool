from bw import *
import subprocess
N=[]; ts=lambda:[G("static:UnityEngine.Time timeScale"),G(PR+"._camOn"),P()]
def at(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v),"wait .4"])
b=ts(); p=won("zzia"); time.sleep(1); key("39")
for k,t in (("inv",3.36),("book",7.05),("closed",9.9)): at(t); S("n"+k,w=640,wait=.05); N.append("n"+k)
b=ts(); print("in the replay",b); key("39"); time.sleep(.5); print(R(["call %s.Failed"%PR])[-160:]); print("at once",ts()); S("nfail",w=640,wait=.05); time.sleep(2.5); print("later",ts()); a=P(); dn("11"); time.sleep(.6); up("11"); print("walk",a,P()); S("nwalk",w=640); N+=["nfail","nwalk"]
subprocess.run([sys.executable,"sh.py","n_all","3","420"]+N); print("\n".join(x[:200] for x in log(p,"Replay camera: o|Failed|failed|xception|rror|back as|its own again|stats as")))

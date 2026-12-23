from bw import *
import subprocess
N=[]; p=won("zzit"); time.sleep(1); key("39")
def at(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v),"wait .35"])
for k,t in (("j0",0),("j1",.1),("j2",float(sys.argv[1])-.15),("j3",float(sys.argv[1])+.4),("j4",0)): at(t); S(k,w=900,wait=.05); N.append(k); print(k,G(CK+".T"))
key(ESC); time.sleep(2); S("j5",w=900); N.append("j5"); subprocess.run([sys.executable,"sh.py","j_all","3","620"]+N); print("\n".join(x[:220] for x in log(p,"Replay camera: o|Replay world|ickup|xception|rror")))

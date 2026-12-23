"""wn.py <json> <tag> [names]: seek the best zzb1 run to each time, shots beside the live ones"""
from bw import *
import json,subprocess
def at(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v),"wait .35"])
if __name__=="__main__":
    a=json.load(open(sys.argv[1])); ks=sys.argv[3:] or list(a); p=won("zzb1"); R(["call %s.SetView FirstPerson"%PR]); key("39"); print("playing",G(CK+".Playing")); N=[]
    for k in ks: at(a[k]); S("w"+k,w=960,wait=.05); N+=[k,"w"+k]
    subprocess.run([sys.executable,"sh.py",sys.argv[2],"4","470"]+N); print("\n".join(x[:240] for x in log(p,"Replay (cards|prompts|camera)|xception|rror|not found")))

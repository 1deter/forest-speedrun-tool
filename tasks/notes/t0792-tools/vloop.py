import sys,json,re,time
import vexp
from t791 import relaunch,G
# args: tag site cap(0=none) count [nread]
tag,site,cap,count=sys.argv[1],int(sys.argv[2]),int(sys.argv[3]),int(sys.argv[4])
n0=int(sys.argv[5]) if len(sys.argv)>5 else 1
for i in range(count):
    relaunch()
    late=["set static:UnityEngine.Application targetFrameRate %d"%cap] if cap else []
    nread=5400 if not cap else int(16.5*cap*1.15)
    nread=min(nread,5400)
    vexp.go(tag,n0+i,site,3.64,late=late,nread=nread,presses=24 if cap else 160)
    o=open("%s-%d.final"%(tag,n0+i),encoding="utf-8").read()
    pos=re.findall(r"position\.([xyz]) = (\S+)",o)[:3]; can=re.search(r"activeCannibals\.Count = (\d+)",o)
    print("RESULT",tag,n0+i,"site",site,"cap",cap,pos,"cannibals",can.group(1) if can else None)
G.close()

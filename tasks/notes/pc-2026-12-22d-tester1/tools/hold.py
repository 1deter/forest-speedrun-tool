"""hold.py <spot> <n> [pre..]: hands over 4 s after a restart"""
import sys,os,re,quick as q
from hands2 import hands,poll
out=open("../notes/pr107-door-88a778ee.txt","a",encoding="utf-8")
s=sys.argv[1]
for i in range(int(sys.argv[2])):
    pos=os.path.getsize(q.LOG); t=q.bridge(sys.argv[3:]+["restart "+s,"echo POLL"]+poll(30)+["shot hold%d"%i,"wait 0.2"],90)
    r="hands #%d: %s | bag %s | %s"%(i+1,hands(t.split("\nPOLL",1)[1]),[int(q.num([l])) for l in q.bridge(["call static:TheForest.Utils.LocalPlayer Inventory.AmountOf %d false"%k for k in(80,48)]).splitlines() if "returned" in l],re.findall(r"held at capture:[^\n]{0,300}",q.log_since(pos))); print(r,flush=True); out.write(r+"\n")

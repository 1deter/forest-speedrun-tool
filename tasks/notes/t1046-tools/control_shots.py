import sys,os,re,time; sys.path.insert(0,os.path.dirname(os.path.abspath(sys.argv[0])))
import quick as q
from PIL import Image
mode=sys.argv[1]; cmds=sys.argv[2:]
pos=os.path.getsize(q.LOG); print(q.bridge(cmds,60)[-900:])
pat="New game start: .*control after" if mode=="new" else None
t=time.time()
if mode=="new":
    while time.time()-t<80 and not re.search(pat,q.log_since(pos)): time.sleep(0.1)
else:
    while time.time()-t<80:
        r=q.bridge(["get static:TheForest.Utils.LocalPlayer IsInWorld"],60)
        if "= True" in r: break
print("control at",round(time.time()-t,1))
for i in range(4):
    q.bridge(["shot ctl-%s-%d"%(mode,i),"wait 0.4"],60)
    p=os.path.join(q.DIR,"ctl-%s-%d.png"%(mode,i)); im=Image.open(p).convert("RGB"); im.resize((800,520)).save(os.path.join(os.path.dirname(os.path.abspath(sys.argv[0])),"ctl-%s-%d.jpg"%(mode,i)))
time.sleep(4)
print("\n".join(l[:200] for l in q.log_since(pos).splitlines() if re.search("Hundred|full message|plane axe given",l)))

from wt import *
import z; z.PRE="w"
VW=lambda: G(LP+" Inventory.CurrentView")
def one(m,k,spot,row):
    R(["select "+spot,"tab close"]); time.sleep(.4)
    p=pos(); key(k); time.sleep(1.1); v=VW(); R(["tab practice","wait .4"]); (has_watch() or ck(630,row)); time.sleep(.3); assert has_watch()
    ck(800,510); time.sleep(.5); st(m+" 0.5 s"); print(v,"->",VW()); L(p,"|player yet|main camera|eplay|Practice:")
    time.sleep(1.5); st(m+" 2 s"); key(k); time.sleep(.8); st(m+" its key"); print(VW()); key(ESC); time.sleep(1.2); st(m+" ESC"); print(VW(),OPEN())
    if OPEN()=="True": key(ESC); time.sleep(.6)
    if "World" not in VW(): key(k); time.sleep(1.1); print("closed",VW())
for a in sys.argv[1:]: m,sp,r=a.split(":"); one(m,"0F" if m=="inv" else "21",sp,int(r))
sheet(4)

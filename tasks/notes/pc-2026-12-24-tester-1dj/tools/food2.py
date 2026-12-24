"""food2.py <part>: T-2296 steps on the spot of food1.py"""
import sys; PT=sys.argv[1]; sys.argv=["x","n"]
from food1 import *
LG=e2e.GAME_ROOT/"BepInEx/LogOutput.log"
def rs(n,shot=False):
    p=LG.stat().st_size; R_("restart "+ID,"waitidle 30","wait .1",timeout=60); l=st(n); b=LG.read_bytes()[p:].decode("utf-8","replace")
    print("     log:"," ; ".join(re.sub(r"^\[.*?\] ","",q)[:230] for q in b.splitlines() if "Bridge #" not in q and re.search("FoodKeeper|xception",q)) or "-",flush=True)
    if shot: R_("wait .8","shot fd_"+n); shots(OUTD,["fd_"+n])
    return l
x,z,a,b,c=json.loads(J.read_text()); fi=lambda: near("Fire2",x,z,4)[0][0]
R_("select "+ID); dll(); t0=time.time()
if PT=="1":
    for i in range(5): R_("wait 5" if i else "wait 0"); rs("1_%d"%i,shot=(i==4))
if PT=="2":
    rs("2_0"); R_("wait 24.5"); st("2_cooked"); R_("shot fd_2c"); rs("2_1",True); R_("wait 20"); st("2_20s"); R_("wait 4"); st("2_24s"); rs("2_2"); shots(OUTD,["fd_2c"])
if PT=="3":
    rs("3_0"); 
    for k in range(2): R_("wait 45",timeout=80)
    R_("wait 3"); st("3_burnt"); R_("shot fd_3b"); rs("3_1",True); R_("wait 5"); st("3_5s"); shots(OUTD,["fd_3b"])

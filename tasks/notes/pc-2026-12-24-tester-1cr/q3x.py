from q01 import *
KH=M+".Ctx.KeyHints.Replay.Value"
print(R(["set %s false"%KH])[-160:])
a=(1920,1080); RES(*a); x=bottom(a,"off1080")
n0=os.path.getsize(q.LOG)
print(R(["get static:TheForest.Utils.PlayerPreferences ShowHud","set static:TheForest.Utils.PlayerPreferences ShowHud false","wait .6"])[-300:]); pt(900,700); S("off_nohud",(0,734,1920,1080),1300)
RES(1366,768); RES(1920,1080)
print([l[24:230] for l in q.log_since(n0).splitlines() if re.search("dial|HUD",l) and "Bridge #" not in l])
R(["set static:TheForest.Utils.PlayerPreferences ShowHud true"])
a=(1024,768); RES(*a); x+=bottom(a,"off768",(.676,),1); R(["set %s true"%KH])
col(x+["off_nohud"],"OFF")

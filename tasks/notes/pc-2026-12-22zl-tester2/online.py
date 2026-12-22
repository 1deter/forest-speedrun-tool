"""online.py <pic> <json> [timing off]: Practice > ONLINE, the spot, the run picked, WATCH; the same times as live"""
import b,sys,json,subprocess,os,quick,re
pic,js=sys.argv[1:3]; off=len(sys.argv)>3; P="call static:RD611"; M="BepInEx_Manager OverlayPlugin._host._modules[practice]"; T=json.load(open("../out/"+js+".json"))["T"]
def go(L,t=60):
    for c,r in b.run("\n".join(L),t):
        x=" / ".join(y for y in r if not y.startswith("ok (") and "__done" not in y)
        if c.startswith(("call","get")) or "rror" in x: print(c[-44:],"|",x.split("returned ")[-1][-230:])
pos=os.path.getsize(quick.LOG)
go(["set static:Cheats GodMode true","call static:TheForest.Utils.Scene WeatherSystem.AllOff","select s-28a000000008","restart s-28a000000008","waitidle 20","wait .5","tab Practice","set %s._page Online"%M,"wait 2.5","set %s._onId s-28a000000008"%M,"wait 1.5","set %s._onPickRun 1"%M]+(["setting features.Timing off"] if off else [])+["wait .4","shot n0","wait .2","call %s.WatchOnline"%M,"wait 3","waitidle 20",P+"Rep State","shot n1","wait .2"])
L=[]
if not off:
    for i,t in enumerate(T): L+=[P+"Rep At %.3f FirstPerson 100"%t,"wait .5","shot v%d"%i,P+"Tr Lefts","wait .1"]
else: L+=["get BepInEx_Manager OverlayPlugin._host._modules[practicerun]._splitsWhy"]
go(L+[P+"Rep Go",P+"Rep Seek 5.5","wait 3","shot n2",P+"Rep State","wait .2"])
if not off: go([P+"Rep Stop","wait .8","get static:UnityEngine.Time timeScale"])
subprocess.run([sys.executable,"img.py","../out/"+pic,"620","n0","n1","n2"]+(["v%d"%i for i in range(len(T))] if not off else []))
for l in open(quick.LOG,"rb").read()[pos:].decode("utf-8","replace").splitlines():
    if re.search(r"xception|\[Error|\[Warn|online|Online|Replay (props|sounds|world|bodies)",l): print("LOG",l[:220])

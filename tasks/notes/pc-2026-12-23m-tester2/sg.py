"""sg.py: one run for T-1551 (icons) and T-1670 (pause menu)"""
from br import *
f=folder("sg"); A.only=["Shelter"]; 
class S_: pass
S=S_(); S.f=f; S.T=ab.Test(t,f,A); S.M=S.T.run_module; T=S.T
G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %s %s._timer.SelectComparison Best"%(P,S.M))
T.spread(); kinds={k[0]:k for k in ab.kinds_of((f/"kinds.txt").read_text(encoding="utf-8"))}
h=[tuple(round(float(v),2) for v in l.split("|")) for l in (f/"heights.txt").read_text(encoding="utf-8").splitlines()]
ks=[(a,kinds["Shelter"][1],kinds["Shelter"][2],kinds["Shelter"][3]) for a in "AB"]; T.plots=ab.plots(h,ks,T.centre,6); T.width={k[0]:k[3] for k in ks}; print(T.plots)
T.spot(); R=Rec(S,None); at=[]
def look(n,*pre):
    r=R.do(*pre,T.clock(),"shot run_"+n); c=[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if "Elapsed" in b.cmd][-1]; at.append((n,c)); R.at.append((n,0,0,0,[c,c],True))
def bp(k): x,z=T.plots[k]; R.do(probe("Stand",x,z-4,0),"wait 0.8",probe("Make","Shelter"),"wait 0.6",probe("Aim",x,z,4),"wait 0.2",probe("Place")); return x,z
def build(x,z): R.do(probe("Build",x,z,9),"wait 1",probe("Away"))
def st(x,z,y=0): return [probe("Stand",x,z,y),"wait 1"]
PM='"HudGui/PauseMenu/Panel - Main/Button - %s"'; O='"HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/%s"'; TAB="Window/DynamicAspectRatioContainer/Display/Button - "
click=lambda o:"call %s GameObject.SendMessage OnClick"%o
R.begin()
x,z=bp("A"); look("hammer",*st(x,z-9)); R.do(*st(x,z-12)); build(x,z); 
for d in (5,9,15,40): look("d%02d"%d,*st(x,z-d))
R.do(*st(x,z-15)); 
for y in (40,90,180,320): look("turn%d"%y,*st(x,z-15,y))
R.do(*st(x,z-15),'axis "Mouse X" 0.6 3'); look("spin1","wait .2"); look("spin2","wait .4"); R.do("wait 3")
look("in2",*st(x,z-2)); look("in2col","press Rotate","wait .8"); look("out9",*st(x,z-9))
X,Z=bp("B"); build(X,Z); mx,mz=(x+X)/2,min(z,Z)
look("two20",*st(mx,mz-18)); 
for d in (30,60,120): look("grp%d"%d,*st(mx,mz-d))
R.do("wait 1"); look("grp120b"); 
R.do(probe("Stand",mx,mz-18,0)); look("open1","wait .05"); look("open2","wait .08"); look("open3","wait .5")
R.do(*st(x,z-12)); look("w1"); look("bag","press Inventory","wait 1.8"); look("bagout","press Inventory","wait 1.8"); look("book","press SurvivalBook","wait 2"); look("bookout","press SurvivalBook","wait 2")
look("p1","press Esc","wait 1"); look("p2","call %s GameObject.SendMessage OnHover true"%(PM%"Continue"),"wait .6"); R.do("call %s GameObject.SendMessage OnHover false"%(PM%"Continue")); R.do(click(PM%"Options")); look("slide","wait .1"); look("opt","wait 1.2")
for k in ("GRAPHICS","GamePlay","Control settings","Keybinding"): look("tab_"+k.split()[0],click(O%(TAB+k)),"wait .9")
R.do(click(O%"Icons/Button - Back")); look("back1","wait .1"); look("p3","wait 1.2"); look("closed","press Esc","wait 1")
R.do("press Esc","wait .5",click(PM%"Continue")); look("closed2","wait 1")
look("f2","tab runs","wait 1"); look("f2out","tab close","wait 1"); look("last",*st(x,z-15))
print("  at",at); (f/"at.json").write_text(json.dumps(R.at)); m=t.log.mark(); R.do("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1))
shots(f,["run_"+a for a,_ in at]); R.do(*st(x,z-15))
open("last.txt","w").write(str(f)+"\n%r"%([x,z,X,Z],))
for l in open(r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace"):
    if re.search(r"Replay (icons|cards|pause|menus)|Exception|playFMOD",l): print(l.strip()[:230])
print(f)

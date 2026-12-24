"""pm.py: the run for T-1670's short steps. Real cursor by sendinput hover."""
from br import *; import subprocess,lib
f=folder("pm"); A.only=["Shelter"]
class S_: pass
S=S_(); S.f=f; S.T=T=ab.Test(t,f,A); S.M=T.run_module
G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")],"tab close","call %s %s._timer.SelectComparison Best"%(P,S.M))
T.spread(); T.spot(); R=Rec(S,None); at=[]
def hover(x,y): r=subprocess.run([sys.executable,str(lib.R)+"/scripts/sendinput.py","hover","0",str(x),str(y)],capture_output=True,text=True); (r.returncode or r.stderr) and print("hover",r.stdout[-200:],r.stderr[-300:])
def look(n,*pre):
    r=R.do(*pre,quiet=True) if pre else []
    r=R.do(T.clock(),"shot run_"+n); at.append([n,[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if "Elapsed" in b.cmd][-1]])
D='"HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/Window/DynamicAspectRatioContainer/%s"'
click=lambda o:"call %s GameObject.SendMessage OnClick"%o
OPT='"HudGui/PauseMenu/Panel - Main/Button - Options"'
SL={"con":D%"Display/BasicSettings/Option - Contrast/Slider","ms":D%"ControlSettings/Panel - Input/Option - Mouse SMOOTHING/Slider","mus":D%"GamePlay/Audio/Option - VolumeMusic/Slider"}
own={}; V="UISlider.value"
R.begin(); st=[probe("Stand",650,-708,0),"wait 1"]
try:
    look("w",*st); R.do("press Esc","wait .8"); hover(200,694); look("lit","wait .5"); hover(1500,300); look("p1","wait .5")
    look("slide",click(OPT),"wait .12"); look("slide2","wait .1"); look("opt","wait 1",*[click(D%("%s/Button - Display"%q)) for q in ("Graphics","GamePlay","ControlSettings","Keybinding")],"wait .8")
    own["con"]=G.get(SL["con"],V); look("con","set %s %s 0.3"%(SL["con"],V),"wait .7")
    R.do("set %s %s %s"%(SL["con"],V,own["con"]),"wait .3"); look("gfx",click(D%"Display/Button - GRAPHICS"),"wait .8")
    look("gam",click(D%"Graphics/Button - GamePlay"),"wait .8"); own["mus"]=G.get(SL["mus"],V); look("mus","set %s %s 0.4"%(SL["mus"],V),"wait .7")
    R.do("set %s %s %s"%(SL["mus"],V,own["mus"]),"wait .3"); look("ctl",click(D%"GamePlay/Button - Control settings"),"wait .8"); own["ms"]=G.get(SL["ms"],V); look("ms","set %s %s 0.6"%(SL["ms"],V),"wait .7")
    R.do("set %s %s %s"%(SL["ms"],V,own["ms"]),"wait .3"); look("key",click(D%"ControlSettings/Button - Keybinding"),"wait .8"); look("bsl","press Esc","wait .1"); look("back","wait 1")
finally:
    print("own",own)
R.do("press Esc","wait .8"); look("bag","press Inventory","wait 1.8"); look("out","press Inventory","wait 1.8")
m=t.log.mark(); R.do("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); shots(f,["run_"+a[0] for a in at])
(f/"at.json").write_text(json.dumps(at)); open("lastpm.txt","w").write(str(f)+"\n"+ab.SPOT); print(f,at)

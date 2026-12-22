"""tt.py <tag> many|one:<s>|btn:<s>|idlekey|idlebtn : from the idle title. A slot pick with the mouse (btn: over the bridge, the window is open), RESTART / F7 at once"""
from z import *
import subprocess; pos=lambda: os.path.getsize(q.LOG)
tag,mode=sys.argv[1:3]; F7="41"; ns=[]
def sh(n): S(tag+n,w=960,wait=.05); ns.append(tag+n)
def lg(l): print("  "+l+"\n    "+"\n    ".join(x[:190] for x in log(p,"Restart '|xception|rror|NOT REST|overlay closed|start state|load failed|title")))
def scene(): return re.search(r"scene '(\w+)'",R(["status"])).group(1)
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","wait .3","select zzt119w"]); assert scene()=="TitleScene"
import wt; R(['set %s[%d].Entry.Value F7'%(wt.HB,wt.keyidx('practice.goToSpot'))]); p=pos(); btn=mode.startswith("btn")
if mode.startswith("idle"):
    if mode=="idlebtn": key(F2); time.sleep(.5); R(["tab practice","wait .3"]); sh("a"); click(1768,1022)
    else: sh("a"); key(F7)
elif btn:
    t=R(["type TitleScreen"]); h=re.search(r"(#-?\d+)  TitleSceneMain",t).group(1); R(["call %s TitleScreen.OnLoad"%h,"wait .5"]); key(F2); time.sleep(.5); R(["tab practice","wait .3"]); sh("a"); front(); I.point_at(1768,1022); time.sleep(.1)
    R(["call %s TitleScreen.OnSlotSelection 1"%h]); t0=time.time()
    while time.time()-t0<float(mode[4:]): I.point_at(1768,1022); time.sleep(.05); I.mouse(0,0,0,2); time.sleep(.09); I.mouse(0,0,0,4); time.sleep(.2)
else:
    click(300,485); time.sleep(.5); click(230,547); time.sleep(.6); sh("a"); front(); I.point_at(230,670); time.sleep(.1); I.mouse(0,0,0,2); time.sleep(.04); I.mouse(0,0,0,4)
    t0=time.time()
    if mode=="many":
        while time.time()-t0<4: I.key(int(F7,16),False); time.sleep(.04); I.key(int(F7,16),True); time.sleep(.06)
    else: time.sleep(float(mode[4:])); key(F7)
t0=time.time(); sh("b"); print("shot b at +%.1f"%(time.time()-t0)); lg("early")
while time.time()-t0<(25 if mode.startswith("idle") else 60):
    t=R(["get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName","get static:ForestOverlay.Game.GameLoading Now"],60)
    if '"' in t and "Now = False" in t: break
    if time.time()-t0>4 and len(ns)==2: sh("c")
    time.sleep(.3)
print("in the game after %.1f s, scene %s, pos %s"%(time.time()-t0,scene(),P())); time.sleep(1.5); sh("d"); lg("all")
subprocess.run([sys.executable,"sh.py",tag+"_all","2","700"]+ns)

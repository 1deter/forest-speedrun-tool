"""op.py: OPTIONS values: change three, WATCH first thing after a load"""
from br import *
f=folder("op2"); A.only=["Shelter"]
class S_: pass
S=S_(); S.f=f; S.T=ab.Test(t,f,A); S.M=S.T.run_module; T=S.T; C=S.M+"._clock"
if G.get(P,S.M+"._camOn")=="True": G.run("call %s %s.ToggleReplayCamera"%(P,S.M),"wait 2")
G.run(*["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")])
T.spread(); T.spot(); R=Rec(S,None); at=[]
def look(n,*pre):
    r=R.do(*pre,T.clock(),"shot run_"+n); at.append([n,[float(e2e.parse_value(b.lines[0]).split()[0]) for b in r if "Elapsed" in b.cmd][-1]])
PM='"HudGui/PauseMenu/Panel - Main/Button - %s"'; O='"HudGui/PauseMenu/LeftScreenAnchor/Panel - Options/Option Panel_Graphics(Clone)/%s"'; BS="Window/DynamicAspectRatioContainer/Display/BasicSettings/Option - "
click=lambda o:"call %s GameObject.SendMessage OnClick"%o
R.begin(); st=[probe("Stand",650,-708,0),"wait 1"]; look("w",*st); look("p1","press Esc","wait .8"); look("opt",click(PM%"Options"),"wait 1")
V=O%(BS+"Vsync/Popup List"); F=O%(BS+"Fov/Slider"); K=O%(BS+"Contrast/Slider")
v0,f0,k0=[G.get(o,c) for o,c in((V,"UIPopupList.value"),(F,"UISlider.value"),(K,"UISlider.value"))]; print("own",v0,f0,k0)
try: R.do(click(O%"Window/DynamicAspectRatioContainer/Display/Button - Display"),"wait .8"); look("dsp"); look("chg","set %s UIPopupList.value %s"%(V,"ON" if v0=="OFF" else "OFF"),"set %s UISlider.value 0.4"%F,"set %s UISlider.value 0.3"%K,"wait .8"); print([G.get(o,c) for o,c in((V,"UIPopupList.value"),(F,"UISlider.value"),(K,"UISlider.value"))])
finally: R.do("set %s UIPopupList.value %s"%(V,v0),"set %s UISlider.value %s"%(F,f0),"set %s UISlider.value %s"%(K,k0),"wait .5"); print([G.get(o,c) for o,c in((V,"UIPopupList.value"),(F,"UISlider.value"),(K,"UISlider.value"))])
look("gfx",click(O%"Window/DynamicAspectRatioContainer/Display/Button - GRAPHICS"),"wait .8")
r=G.run("type UIPopupList 5000 max=60",errors_ok=True)[0]; h=[re.search(r"#-?\d+",l).group(0) for l in r.lines if "PauseMenu" in l and re.search("Draw ?Distance",l,re.I)]; print("draw distance",h[:2])
if h:
    d0=G.get(h[0],"UIPopupList.value"); look("dd","set %s UIPopupList.value LOW"%h[0],"wait .8"); print(d0,"->",G.get(h[0],"UIPopupList.value")); R.do('set %s UIPopupList.value "%s"'%(h[0],d0),"wait .4"); print(G.get(h[0],"UIPopupList.value"))
H='"HudGui/PauseMenu/Panel - Main/Button - Exit To Main Menu"'
R.do("press Esc","wait .8"); look("lit","call %s UIButton.OnHover true"%H,"wait .5"); R.do("call %s UIButton.OnHover false"%H,"press Esc","wait .8"); look("out"); m=t.log.mark(); R.do("tp %.2f %.2f %.2f 0"%T.end,"wait 0.5"); print("finished",t.log.wait(r"finished in (\S+)",m,20,"finish").group(1)); shots(f,["run_"+a[0] for a in at])
G.run("set static:Cheats GodMode true","set static:Cheats NoEnemies true","select "+ab.SPOT,"go "+ab.SPOT,"wait 2",*st); m=t.log.mark()
R.do("call %s %s.ToggleReplayCamera"%(P,S.M),"wait 3","set %s %s._camView FirstPerson"%(P,S.M)); print("on",G.get(P,S.M+"._camOn"),G.get(P,C+".Duration"))
L=[]
for n,c in at: L+=["set %s %s.Paused true"%(P,C),"set %s %s._camSnap true"%(P,S.M),"set %s %s.T %.4f"%(P,C,c+.004),"wait .6","shot rep_"+n,"wait .1"]
R.do(*L); q=dict(at); goto=lambda n:["set %s %s.T %.4f"%(P,C,q[n]+.004),"wait .6"]
B="get player/player_BASE/LookObject/MainCamNew Blur.enabled"
r=R.do(*goto("opt"),B,"set %s %s._camView ThirdPerson"%(P,S.M),"wait .6",B,"shot x_third","set %s %s._camView FreeCam"%(P,S.M),"set %s %s._camView Free"%(P,S.M),"wait .6",B,"shot x_free","set %s %s._camView FirstPerson"%(P,S.M),"wait .6",B,"call %s %s.ToggleReplayCamera"%(P,S.M),"wait 1",B,B.replace("MainCamNew ","MainCamNew/ParticleCam "),"shot x_esc","press Esc","wait .8",B,"shot x_own","press Esc","wait .8",B,quiet=True)
print([b.lines[0].split("=")[-1] if b.lines else b.error for b in r if b.cmd.startswith("get")]); shots(f,["rep_"+a[0] for a in at]+["x_third","x_free","x_esc","x_own"])
for l in open(r"C:\ForestCopies\2\BepInEx\LogOutput.log",encoding="utf-8",errors="replace").read().splitlines()[-500:]:
    if re.search(r"Replay (icons|cards|pause)|hitch|Exception|playFMOD|not in the game",l) and "Bridge #" not in l: print(l.strip()[:330])
print(f); open("lastop2.txt","w").write(str(f))

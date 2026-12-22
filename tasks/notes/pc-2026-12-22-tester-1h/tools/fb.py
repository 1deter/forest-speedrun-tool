from z import *
import z
MO="BepInEx_Manager OverlayPlugin._host._modules[debugview]"
GAM=["get static:PlayerPreferences %s"%k for k in("GammaWorldAndDay","GammaCavesAndNight","Brightness","Contrast")]
def gam(): return re.findall(r" = ([\d.-]+)",R(GAM))
def probe(): return G("static:UnityEngine.RenderSettings ambientLight")
place,xyz,tod=sys.argv[1],sys.argv[2],sys.argv[3]
if xyz!="-":
    if not isOn(): key("4A"); time.sleep(.4)
    flyto(*[float(v) for v in xyz.split(",")],tol=.5); 
    R(["set %s._noclip._pitch 5"%MO]); time.sleep(1.5)
if tod!="-": R(["set static:TheForestAtmosphere Instance.TimeOfDay "+tod,"wait 2.5"])
g0=gam(); names=[]
def sh(n): S(place+n,w=800,wait=.4); names.append(place+n)
sh("-off")
for lv in(20,60,100):
    R(["set %s._brightLevel %d"%(MO,lv),"set %s._brightCfg.Value %d"%(MO,lv),"set %s._brightOn true"%MO]); time.sleep(.3); sh("-%d"%lv)
R(["set %s._brightOn false"%MO]); sh("-off2")
print(place,P(),"gamma same:",g0==gam(),g0,"god",G("static:Cheats GodMode"),"cave",G("%s IsInCaves"%LP))
subprocess.run([sys.executable,"sh.py",place+"_all","3","640"]+names)

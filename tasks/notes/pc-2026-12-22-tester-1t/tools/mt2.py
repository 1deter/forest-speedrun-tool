"""mt2.py: a real multi-thrower next to zzbm's start shoots a timed bomb, then dynamite, in one run; window grabs"""
from mt import *
from bw import Grab
R(["set static:Cheats GodMode true","call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","tp 534 83.4 85.6 20","wait 1"])
old=re.findall(r"^(#-\d+)  MultiThrowerBuilt",R(["find MultiThrowerBuilt(Clone) 300"]),re.M)
T=old[0] if old else inst(pref())
if not old: R(["set %s Transform.position 537,82.3,96"%T,"wait .5"])
kids=R(["inspect %s 7"%T]); 
an=re.search(r"(#-?\d+) [^\n]*\{[^}\n]*rockThrowerAnimEvents",kids).group(1); ho=re.search(r"(#-?\d+) [^\n]*\{[^}\n]*MultiThrowerItemHolder",kids).group(1); print("thrower",T,an,ho)
x=R(["get %s rockThrowerAnimEvents.rockAmmo[0].transform"%an,"get %s MultiThrowerItemHolder._ammoLoaded"%ho]); print(x[:500]); ra=re.search(r"= (#-?\d+)",x).group(1)
R(["select zzbm","restart zzbm","wait 1"]); p=os.path.getsize(q.LOG); S("mt0",w=800); key("11",.1); g=Grab(); t0=time.time(); from bw import CK
EL="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"; a=time.time(); off=(a+time.time())/2-float(G(EL))
for it,x in((29,532),(175,538)):
    t=R(["set %s MultiThrowerItemHolder._ammoLoaded[0] %d"%(ho,it),"call %s MultiThrowerItemHolder.SpawnEquipmentItemView %s %d"%(ho,ra,it),"set %s rockThrowerAnimEvents.landTarget %d,82,118"%(an,x),"set %s rockThrowerAnimEvents.ammoCount 1"%an,"wait .3","call %s rockThrowerAnimEvents.throwRocks"%an,"wait .3","type MultiThrowerProjectile 60","type Bomb 60","wait 3.6"]); print(t[-700:])
g.end("mt",off); S("mt1",w=800); R(["tp 900 90 900","wait 1.5"]); print("\n".join(x[:260] for x in log(p,"Replay (props|sounds)|finished|xception|rror")))

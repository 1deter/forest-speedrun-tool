"""ev.py: spot starting on event rope-grab (fired by the plugin's own recorder, over the bridge); W real; per-frame samples"""
from ar4 import *
EL="get %s._timer.Run.Elapsed"%T; PO="get player Transform.position"; F="call static:ForestOverlay.Game.GameEvents RecordWorld rope-grab null false false"
R(["call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","set static:Cheats GodMode true","select zze"]); p=os.path.getsize(q.LOG); import threading
def el(t): return [float(x) for x in re.findall(r"Elapsed = (\S+)",t)]
print(R([F])[-200:])
def rnd(l,first):
    a=el(R(first+[EL]*20+["wait .5",EL])); print(l,"before the event, W walked a little: max clock",max(a))
    dn("11"); time.sleep(.25); up("11"); print("   walked, clock",G("%s._timer.Run.Elapsed"%T),P()); S("ev%sa"%l,w=640,wait=.02)
    e=el(R([EL]*3+[F]+[EL]*12+[F]+[EL]*12)); print("   event after 3, again after 15:",[round(x,3) for x in e])
    dn("11"); t=time.time()
    while time.time()-t<3 and len(log(p,"finished in"))<int(l): time.sleep(.02)
    up("11"); S("ev%sb"%l,w=640,wait=.02)
rnd("1",[F,"restart zze"]); time.sleep(1.5); rnd("2",[]); time.sleep(1.5)
print("\n".join(x[:170] for x in log(p,"Run '|xception|\\[Error")))

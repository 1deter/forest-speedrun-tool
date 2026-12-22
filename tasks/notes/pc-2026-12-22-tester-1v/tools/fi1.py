"""fi1.py: a run with the book (open, page, close), the bag, then on fire; the fire's sound instances read while on and after it is out"""
from z import *
from bw import Grab
EL="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"; SW="static:ForestOverlay.Game.SoundWatch"
R(["set static:Cheats GodMode true","select zzbm","restart zzbm","wait 1.5"]); p=os.path.getsize(q.LOG); key("11",.1); g=Grab(); a=time.time(); v=float(G(EL)); off=(a+time.time())/2-v
def mk(n): print("%5.1f %s"%(time.time()-off,n),flush=True)
mk("book"); key("30"); time.sleep(1.8); S("f0",w=640,wait=.02); mk("page"); click(1150,560); time.sleep(.8); S("f1",w=640,wait=.02); mk("close"); key("30"); time.sleep(1.5)
mk("bag"); key("17"); time.sleep(1.3); S("f2",w=640,wait=.02); key("17"); time.sleep(1.2)
mk("burn"); print(R(["call %s Stats.Burn"%LP])[-200:]); time.sleep(1); S("f3",w=640,wait=.02)
def live():
    n=int(re.search(r"Count = (\d+)",R(["get %s Live.Count"%SW])).group(1)); return n,re.findall(r"Sound = (\d+)",R(["get %s Live[%d].Sound"%(SW,i) for i in range(n)]))
for k in range(9): mk("live %s fire %s"%(live(),G("%s Stats.IsLit"%LP) if 0 else G("%s Stats.FireAura"%LP)[:40] if 0 else "")); time.sleep(1.5)
S("f4",w=640,wait=.02); print(R(["fields %s"%SW])[-900:]); n=live()[0]
print(R([c for i in range(n) for c in ("get %s Live[%d].Instance"%(SW,i),)])[-600:]); g.end("fiL",off)

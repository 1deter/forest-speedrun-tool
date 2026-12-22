"""fi2.py: end the run; a second run with Burn twice, 4 s apart: which fire sounds are still live 25 s after, and their state"""
from z import *
SW="static:ForestOverlay.Game.SoundWatch"; EL="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"
p=os.path.getsize(q.LOG); R(["tp 900 90 900","wait 1.5"]); print("\n".join(x[:200] for x in log(p,"Replay (sounds|props): the run|finished")))
def live():
    n=int(re.search(r"Count = (\d+)",R(["get %s Live.Count"%SW])).group(1)); return n,re.findall(r"Sound = (\d+)",R(["get %s Live[%d].Sound"%(SW,i) for i in range(n)]))
R(["select zzbm","restart zzbm","wait 1.5"]); key("11",.1); time.sleep(.5); R(["call %s Stats.Burn"%LP]); time.sleep(4); R(["call %s Stats.Burn"%LP]); t0=time.time()
while time.time()-t0<24: time.sleep(2.4); print("%.1f"%(time.time()-t0),live(),G("static:TheForest.Utils.LocalPlayer Stats.IsLit"))
S("f5",w=640); n=live()[0]
for i in range(n): print(R(["get %s Live[%d].Instance"%(SW,i),"fields %s Live[%d].Instance"%(SW,i),"call %s Live[%d].Instance.isValid"%(SW,i),"call %s Live[%d].Instance.getPlaybackState PLAYING"%(SW,i),"call %s Live[%d].Instance.getVolume 0"%(SW,i)])[-1200:])
p=os.path.getsize(q.LOG); R(["tp 900 90 900","wait 1.5"]); print("\n".join(x[:200] for x in log(p,"Replay (sounds|props): the run|finished")))

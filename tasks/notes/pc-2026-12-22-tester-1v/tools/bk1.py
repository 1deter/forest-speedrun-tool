"""bk1.py: a run with the book opened, a page turned, closed (the game's own calls: B does nothing on this PC), and the bag; then WATCH: sounds started"""
from snw import *
import asspot
D=os.path.dirname(q.DIR); 
R(["select zzbm","restart zzbm","wait 1.5"]); p=os.path.getsize(q.LOG); key("11",.1); time.sleep(.5); CV="get static:TheForest.Utils.LocalPlayer Inventory.CurrentView"
R(["call %s Create.OpenBook"%LP]); time.sleep(2.2); S("k0",w=640,wait=.05); print(re.findall(r" = .*",R([CV]))); centre(); I.mouse(0,0,-120,0x800); time.sleep(1); S("k1",w=640,wait=.05)
key("0F",.1); time.sleep(1.5); print(re.findall(r" = .*",R([CV]))); 
if "Book" in G("static:TheForest.Utils.LocalPlayer Inventory.CurrentView"): print("closing by call",R(["call %s Create.CloseTheBook false"%LP])[-80:]); time.sleep(1.5)
key("0F",.12); time.sleep(1.5); key("0F",.12); time.sleep(1.2); R(["tp 900 90 900","wait 1.5"])
print("\n".join(x[:160] for x in log(p,"Replay (sounds|props): the run|finished"))); d=D+r"\runs\zzbm"; f=max((os.path.join(d,x) for x in os.listdir(d) if x.endswith(".run")),key=os.path.getmtime)
import shutil; shutil.copy(f,r"..\runs\book.run"); asspot.asspot("zzbook",r"..\runs\book.run")
k=[l.split("|")[1] for l in open(f,encoding="utf-8-sig") if l.startswith("yn|")]; print(k)
p=won("zzbook"); R(["call static:ForestOverlay.Game.SoundProbe Begin"]); time.sleep(12); print(st()); r=R(["call static:ForestOverlay.Game.SoundProbe Report"]); print([x[:140] for x in (r+q.log_since(p)).splitlines() if re.search("book|inventory|page",x,re.I) and "Bridge" not in x][:14]); R(["call static:ForestOverlay.Game.SoundProbe End"]); key(ESC); time.sleep(1); print(log(p,"could not|xception|sounds"))

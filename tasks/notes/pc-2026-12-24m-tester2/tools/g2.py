from z import *
from PIL import Image
d=json.load(open("h.json")); seek(d["9back"]-1); play(); time.sleep(1); print("T",T(),"cam",G.get("camera","Transform.position")); m=mark()
R("call %s %s.ToggleReplayCamera"%(P,M),"shot n_first","wait 1","shot n_1s"); print("runner's place",left(386,1062,80)[:70],"| watcher's",left(650,-693,60)[:70]); time.sleep(50)
z("call static:Zv1 Things %s/things1.txt"%O); snap("n1"); diff("n0","n1"); print("runner's place 50 s on",left(386,1062,80)[:70]); since(m); shot("n_first","n_1s"); sheet(["n_before","n_first","n_1s"],"n.jpg",w=480,c=3)
a,b=[Image.open(O+"/%s_5axe.png"%k).convert("RGB").crop((300,780,900,1080)) for k in "hr"]; o=Image.new("RGB",(1200,300)); o.paste(a,(0,0)); o.paste(b,(600,0)); o.save(O+"/axe.jpg")

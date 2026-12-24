"""z4.py: step 4: JustSave with the run at its far end, the replay goes on, ESC; then that save loaded; Snap each"""
from zl import *
D=os.path.expanduser(r"~\AppData\LocalLow\SKS\TheForest"); st=lambda:[(n,s,os.path.getmtime(os.path.join(D,n,"SinglePlayer",s,"__RESUME__"))) for n in ("0","76561197966559397") for s in ("Slot1","Slot5") if os.path.exists(os.path.join(D,n,"SinglePlayer",s,"__RESUME__"))]
a=st(); R(["select zz3","go zz3","wait 4"]); snap("d_0"); m=mark(); watch(); seek(10.9); play(True); time.sleep(3); print("paused",G(M+"._clock.Paused"),"T",G(M+"._clock.T"))
z("call static:TheForest.Utils.LocalPlayer Stats.JustSave","wait 1.5")
t=R(["type SaveSlotSelectionScreen"]); h=re.search(r"(#-?\d+)  ",t.split("\n",1)[1]); print(t[:300]); S("d_menu",None,900)
if h: z("call %s SaveSlotSelectionScreen.OnSlotSelection Slot1"%h.group(1),"call %s SaveSlotSelectionScreen.OnSlotConfirmed"%h.group(1),"wait 3")
b=st(); print("written:",[x[:2] for x,y in zip(b,a) if x!=y]); print("cam",on(),"T",G(M+"._clock.T")); snap("d_r"); play(); time.sleep(1.5); esc(); time.sleep(1); snap("d_1"); time.sleep(5); snap("d_2")
diff("d_0","d_r"); diff("d_0","d_1"); diff("d_0","d_2"); since(m,"far views|xception|not all|not put back|slot|save"); S("d_end",None,900)
import shutil; reload_(); R(["go zz3","wait 5"]); snap("d_L"); diff("d_0","d_L")

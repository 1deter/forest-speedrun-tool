"""lf2.py: what stands at the scene's root in a replay and after each way out (roots needs its filter word)"""
from snw import *
def left(): return sorted(re.findall(r"  (ForestOverlay_\S+)",R(["roots ForestOverlay"])))
print("before",left())
for way in ("ESC","RESTART","WATCH again","quick load"):
    won(); seek(31.4); time.sleep(.5); a=left()
    if way=="ESC": key(ESC)
    elif way=="RESTART": R(["restart zzbm"])
    elif way=="WATCH again": R(["call %s.ToggleReplayCamera"%PR])
    else: R(["restart zzcab"])
    time.sleep(1.2); print(way,"in the air",a,"-> left",left(),"cam",G(PR+"._camOn"),flush=True)
print("error lines",len(log(0,"xception|^Error")))

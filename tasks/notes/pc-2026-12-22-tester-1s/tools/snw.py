"""snw.py: WATCH zzbm's newest run: sounds at pause, jumps, speeds, and what is left after each way out"""
from bw import *
SN=PR+"._sounds"; LI="FMOD_Listener"
def seek(t): v=float(G(CK+".T")); R(["call %s.Seek %.3f"%(CK,t-v)])
def st(): 
    t=R(["get %s._on.Count"%SN,"get %s._played"%SN,"get %s.T"%CK]); v=re.findall(r" = ([\d.]+)",t); return dict(loops=v[0],played=v[1],T=v[2])
def left(): return re.findall(r"ForestOverlay_[^ ]*",R(["roots"]))
def ear():
    t=R(["type "+LI,"get player Transform.position","get camera Transform.position","get %s._camView"%PR]); return re.findall(r"^#\S+  \S+  (\([^)]*\))",t,re.M),re.findall(r"= (\([^)]*\)|\w+)",t)
if __name__=="__main__":
    base=left(); print("before",base); p=won(); print("on",st())
    seek(31.3); time.sleep(.7); print("bomb in the air, playing",st(),left())
    R(["set %s.Paused true"%CK]); time.sleep(.4); a=st(); S("sn0",w=640,wait=0); time.sleep(1.5); print("paused",a,"1.5 s later",st())
    R(["set %s.Paused false"%CK]); time.sleep(.5); print("on again",st())
    for x in (3,31.5,12,32,8,33,1): seek(x); time.sleep(.12)
    print("7 jumps in 1 s",st())
    seek(31.2); time.sleep(.3); a=st()["played"]
    for x in (32,32.4,32.8,33.2): seek(x); time.sleep(.05)
    print("jumps on the bar inside the tick: played",a,"->",st())
    f=re.findall(r"^\S+ = .*|^  (_\w*[sS]peed\w*) = (.*)",R(["fields "+CK]),re.M); print(f)
    for v in ("FirstPerson","Chase","Trajectory","Free"): R(["call %s.SetView %s"%(PR,v),"wait 1"]); print(v,ear())
    for way in ("ESC","ESC","RESTART","WATCH again","quick load"):
        if G(PR+"._camOn")!="True": won()
        seek(31.4); time.sleep(.6); a=(st(),len(left()))
        if way=="ESC": key(ESC)
        elif way=="RESTART": R(["restart zzbm"])
        elif way=="WATCH again": R(["call %s.ToggleReplayCamera"%PR])
        else: R(["restart zzcab"])
        time.sleep(1.5); print(way,a,"-> left",left(),"loops",G(SN+"._on.Count"),"cam",G(PR+"._camOn"))
    print("\n".join(x[:200] for x in log(p,"Replay sounds: the|could not|xception|rror")))

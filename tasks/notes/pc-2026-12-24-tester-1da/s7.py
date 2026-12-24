"""s7.py <spot>:<in|out>:<delay>:<watch s> ..."""
from d import *
ns=[]; NM=dict(zza="zz state",zzn="zz none",zzd="zz door",zzl="zz long")
for a in sys.argv[1:]:
    s,way,d,w=a.split(":"); n="w"+re.sub(r"\W","",a); p=log_size()
    if way=="in": c=["restore q3surf","wait .8"]+IN
    else: c=["restore q3cave2","wait 2","axis Vertical -1 1.5","wait 1.7"]
    c+=[CL("watch "+NM[s]) if 0 else "select "+s]*(s=="zzn")+["player",HELD,"press Take","wait "+d,CL("watch "+NM[s]),"wait "+w,"get %s._camOn"%RM,"player","shot "+n+"a","call %s.ToggleReplayCamera"%RM,"wait .1","player","wait 1","player","shot "+n+"b","wait 2.5","player",HELD,CAVES]
    c+=["axis Vertical %s 0.6"%("-1" if way=="in" else "1"),"wait .8","player"]
    t=bridge(c); print("==",a,held(t),re.findall(r"_camOn = (\w+)",t),re.findall(r"IsInCaves = (\w+)",t),[l for l in t.splitlines() if "error" in l]); print("\n".join(raw(t))); lg(p,r"xception|MoveWatch|ended|runner back|Replay camera: (on|off|not)|not put|NotDone|areas after",230); ns+=[n+"a",n+"b"]
sheet(ns,"W"+re.sub(r"\W","",sys.argv[1]),2,640)

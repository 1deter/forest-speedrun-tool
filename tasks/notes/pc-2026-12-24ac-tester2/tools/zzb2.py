import sys; W=sys.argv[1]; sys.argv=["x"]
import z as Z
from ob import *
"""zzb2.py before | after : T-2153 8, the bushes before a save and after quit and load"""
M="OverlayPlugin._host._modules[practicerun]"; J=Path(D+"out/bushes.json")
def bushes():
    R("tp 655 95.1 -686 90","wait 4"); o={}
    for ty in ("touchBendingCollisionGS","touchBendingCollisionGSMultiple","BushDamage"):
        o[ty]=sorted(re.sub(r"^#-?\d+ +|  [\d.]+ m.*","",l) for l in R("type %s 60 max=900"%ty)[0].lines if l.startswith("#"))
    return o
if W=="before":
    if G.get(P,M+"._camOn")=="True": R("set %s %s._clock.T 16"%(P,M),"set %s %s._clock.Paused false"%(P,M),"wait .8","call %s %s.ToggleReplayCamera"%(P,M),"wait 6")
    a=bushes(); R("shot s1"); J.write_text(json.dumps(a)) if 0 else J.write_text(__import__("json").dumps(a)); print({k:len(v) for k,v in a.items()})
    t0=time.time(); R(*Z.save_lines(Z.slot()),"wait 2","shot s2"); Z.saved(t0); sheet(["s1","s2"],2,"s12.jpg")
else:
    e2e.load_slot(t,5); R("tab close"); b=bushes(); R("shot s3"); a=__import__("json").loads(J.read_text()); print({k:len(v) for k,v in b.items()})
    for k in a: print(k,"gone",[x for x in a[k] if x not in b[k]][:5],len(set(a[k])-set(b[k])),"new",len(set(b[k])-set(a[k])))
    sheet(["s3"],1,"s3.jpg")

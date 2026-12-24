"""run C-bush: which bushes; walks"""
import sys; sys.argv=["x","none"]
from fa import *
from PIL import Image
NAMES="touchBendingCollisionGS touchBendingCollisionGSMultiple".split()
def bushes(px,pz,rad):
    o=[]
    for k in NAMES:
        for l in R_("type %s 200"%k)[0].lines:
            m=re.search(r"#-?\d+",l)
            if not m: continue
            b=G.run("get %s Transform.position"%m.group(0),"get %s GameObject.name"%m.group(0),errors_ok=True)
            if b[0].error or not b[0].lines: continue
            p=e2e.parse_vec(b[0].lines[0]); d=((p[0]-px)**2+(p[2]-pz)**2)**.5
            if d<rad: o.append((round(d,1),b[1].lines[0].split('"')[1],tuple(round(v,1) for v in p),m.group(0)))
    return sorted(o)
if __name__=="__main__":
    print(q("Clear")); 
    for x,z in ((650,-693),(658,-697.7),(640,-690)):
        R_("tp %s 94 %s 90"%(x,z),"wait 1.2"); print(x,z); [print("  ",b) for b in bushes(x,z,16)[:12]]
    r=R_("inspect player")[0].lines; print([l[:120] for l in r if "ouchBend" in l][:5]); print([l[:160] for l in R_("type touchBendingPlayerListener 50")[0].lines][:10])

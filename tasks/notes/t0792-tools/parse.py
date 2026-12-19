import re,sys,json
import numpy as np
from rng import seed_states,step
def parse_out(fn):
    """-> list of frames: dict(id, rnd=(s0..s3) or None, tsl, count)"""
    txt=open(fn,encoding="utf-8").read()
    recs=[]
    for m in re.finditer(r"> #(\d+) (.*?)\n(.*?)< #\1 (ok|error[^\n]*)",txt,re.S):
        i=int(m.group(1)); cmd=m.group(2); body=m.group(3)
        if cmd.startswith("fields static:UnityEngine.Random"):
            v=re.findall(r"s[0-3] = (-?\d+)",body)
            recs.append((i,"rnd",tuple(int(x) for x in v) if len(v)==4 else None))
        elif "timeSinceLevelLoad" in cmd:
            v=re.search(r"= ([-\d.eE]+)",body); recs.append((i,"tsl",float(v.group(1)) if v else None))
        elif "allSkinnySpawns.Count" in cmd:
            v=re.search(r"= (\d+)",body); recs.append((i,"cnt",int(v.group(1)) if v else None))
        elif "planecrash" in cmd:
            v=re.search(r"= (\w+)",body); recs.append((i,"pc",v.group(1) if v else None))
        else: recs.append((i,"cmd",cmd+" => "+body.strip()[:80]+" "+m.group(4)))
    return recs
def stream_index(seeds,kmax):
    """dict state(w,x) -> (seed,k) for given seeds"""
    idx={}
    for sd in seeds:
        x,y,z,w=seed_states(np.array([sd],dtype=np.int64).astype(np.uint32))
        x,y,z,w=int(x[0]),int(y[0]),int(z[0]),int(w[0])
        for k in range(kmax+1):
            idx[(x,y,z,w)]=(sd,k)
            t=(x^(x<<11))&0xFFFFFFFF
            x,y,z,w=y,z,w,(w^(w>>19)^t^(t>>8))&0xFFFFFFFF
    return idx
def u(t): return tuple(v&0xFFFFFFFF for v in t)

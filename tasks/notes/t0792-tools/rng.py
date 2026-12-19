import numpy as np
M=np.uint32(1812433253)
def seed_states(seeds):
    x=seeds.astype(np.uint32); 
    with np.errstate(over='ignore'):
        y=x*M+np.uint32(1); z=y*M+np.uint32(1); w=z*M+np.uint32(1)
    return x,y,z,w
def step(x,y,z,w):
    t=x^(x<<np.uint32(11))
    nw=w^(w>>np.uint32(19))^t^(t>>np.uint32(8))
    return y,z,w,nw
def search(targets,lo=-30000,hi=60000,kmax=6000):
    """targets: list of (s0,s1,s2,s3) signed ints -> {target: (seed,k)}"""
    tg={tuple(np.uint32(np.int64(v)&0xFFFFFFFF) for v in t):t for t in targets}
    tw=np.array(sorted({k[3] for k in tg}),dtype=np.uint32)
    seeds=np.arange(lo,hi,dtype=np.int64)
    x,y,z,w=seed_states(seeds.astype(np.uint32))
    found={}
    for k in range(kmax+1):
        m=np.isin(w,tw)
        if m.any():
            for i in np.nonzero(m)[0]:
                key=(x[i],y[i],z[i],w[i])
                if key in tg and tg[key] not in found:
                    found[tg[key]]=(int(seeds[i]),k)
        x,y,z,w=step(x,y,z,w)
    return found
if __name__=="__main__":
    # self-test: seed 1765000000 two draws
    import json,sys
    r=json.load(open(sys.argv[1]))
    targets=[];meta={}
    for s in r:
        for h in("control+5","control+35"):
            if h in s and s[h].get("random"):
                rr=s[h]["random"]; t=(rr["s0"],rr["s1"],rr["s2"],rr["s3"]); targets.append(t); meta[t]=(s["side"],s["path"],s.get("control"),h)
    print(len(targets),"targets")
    f=search(targets)
    print(len(f),"found")
    for t,(sd,k) in list(f.items())[:40]:
        print(meta[t],sd,k)

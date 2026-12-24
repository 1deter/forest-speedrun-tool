"""tal.py: per stop, looks by kind: run | off | on"""
import os,collections,sys
Z=r"C:/Users/user/AppData/Local/Temp/claude/s/535058060499/scratchpad/r/z10/"
def t(f):
    c=collections.Counter()
    if not os.path.exists(Z+f): return None
    for l in open(Z+f,encoding="utf-8",errors="replace"):
        a=l.rstrip("\n").split("|"); c[a[0].replace("LOD_",""),a[4]]+=1
    return c
W=sys.argv[1:] or ["rec","off","on"]
for i in range(5):
    print("stop",i)
    C=[t("%s%d_10.txt"%(w,i)) for w in W]; ks=sorted({k for c in C if c for k in c})
    for k in ks:
        v=[c[k] if c else "-" for c in C]
        if len(set(v))>1: print("  %-22s"%" ".join(k)," ".join("%5s"%x for x in v))

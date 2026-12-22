"""kb.py <run files>: KB a minute of the actors' lines (x*, w) and of the rest"""
import sys,re
for f in sys.argv[1:]:
    x=o=0
    for l in open(f,"rb"):
        k=l.split(b"|")[0]
        if k==b"w" or k[:1]==b"x": x+=len(l)
        else: o+=len(l)
    d=float(re.search(r"_([\d.]+)\.run",f).group(1))/60; print(f[-22:],"actors %.0f KB/min"%(x/1024/d),"rest %.0f"%(o/1024/d))

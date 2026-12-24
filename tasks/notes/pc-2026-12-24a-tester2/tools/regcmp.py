import subprocess
subprocess.run(["reg","export",r"HKCU\Software\SKS\TheForest",r"C:\ForestCopies\t53\reg-now.txt","/y"],capture_output=True)
a,b=[dict(l.split("=",1) for l in open(r"C:\ForestCopies\t53\reg-%s.txt"%n,encoding="utf-16").read().splitlines() if "=" in l) for n in("start","now")]
for k in sorted(set(a)|set(b)):
    if a.get(k)!=b.get(k): print(k,(a.get(k) or"-")[:80],"->",(b.get(k) or"-")[:80])

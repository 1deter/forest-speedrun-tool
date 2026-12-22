"""lg.py [regex]: plugin log lines since the last call"""
import sys,re,os
L=r"C:\ForestCopies\2\BepInEx\LogOutput.log"; m=r"C:\ForestCopies\t17\out\log.mark"
a=int(open(m).read()) if os.path.exists(m) else 0
if a>os.path.getsize(L): a=0
f=open(L,"rb"); f.seek(a); d=f.read(); open(m,"w").write(str(a+len(d)))
r=re.compile(sys.argv[1] if len(sys.argv)>1 else ".")
for l in d.decode("utf-8","replace").splitlines():
    if r.search(l) and "Bridge:" not in l: print(l[:420])

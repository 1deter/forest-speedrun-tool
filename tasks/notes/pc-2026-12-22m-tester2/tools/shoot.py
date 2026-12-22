"""shoot.py <n> <out.jpg> <w> <run|-> <t:View:opacity> ...: watches a run (- = go on), one shot per item, a montage"""
import sys,b,subprocess,re
n,out,w,run=sys.argv[1:5]; q="call static:RD%sRep "%n; L=[]
if run!="-": L+=[q+"Stop","wait 0.5",q+"Watch C:/ForestCopies/t10/runs/%s.run none"%run,"wait 3"]
import os,glob
[os.remove(f) for f in glob.glob(r"C:\ForestCopies\2\BepInEx\config\ForestOverlay\bridge\s[0-9].png")]
names=[]
for i,x in enumerate(sys.argv[5:]):
    t,v,o=x.split(":"); nm="s%d"%i; names.append(nm)
    L+=[q+"At %s %s %s"%(t,v,o),"wait 0.7","shot "+nm] if 0 else [q+"At %s %s %s"%(t,v,o),"wait 0.7","shot "+nm,"wait 0.4"]
for c,r in b.run("\n".join(L),100):
    r=" / ".join(r)
    if "Watch" in c or "rror" in r: print(c[-60:],r[:300])
subprocess.run([sys.executable,"img.py",out,w]+names,check=True)

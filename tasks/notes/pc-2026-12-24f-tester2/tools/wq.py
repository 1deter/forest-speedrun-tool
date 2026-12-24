import sys; sys.argv[1:]=["x"]
from b23 import *; import glob,lib
f=Path(sorted(glob.glob(str(lib.SP/"rep2-*")))[-1]); 
class S_: pass
S_.M=G.mod(ab.RECORDER); S_.f=f
class T_: pass
S_.T=T_; T_.folder=f; R=Rec(S_,None); R.c=S_.M+"._clock"
print("wall samples",len(list(f.glob("Wall*.play.txt")))); l=ab.things((f/"Wall_11.txt").read_text(encoding="utf-8")); w=[v for v in l if v.sort=="mesh" and "ForestOverlay" not in v.root]
for v in w[:9]: print("  run",v.root[:26],v.mesh[:22],[round(q,1) for q in v.p])
for i in (0,27,28,29):
    p=f/("Wall%02d.play.txt"%i)
    if p.exists(): print("  play",i,[(v.root[:24],v.mesh[:20],[round(q,1) for q in v.p]) for v in ab.things(p.read_text(encoding="utf-8")) if v.sort=="mesh" and "Fore" in v.root][:8])

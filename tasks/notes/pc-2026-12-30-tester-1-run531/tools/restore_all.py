import hashlib,shutil
from pathlib import Path
S=Path("C:/ForestCopies/t114/start"); B=Path("C:/Program Files (x86)/Steam/steamapps/common/The Forest/BepInEx"); V=Path("C:/Users/user/AppData/LocalLow/SKS/TheForest")
md=lambda p:hashlib.md5(p.read_bytes()).hexdigest()
for s,b in((S/"config",B/"config"),(S/"plugins",B/"plugins"),(S/"patchers",B/"patchers"),(S/"saves",V)):
    was={p.relative_to(s) for p in s.rglob("*") if p.is_file()}; now={p.relative_to(b) for p in b.rglob("*") if p.is_file()}
    new=sorted(now-was); 
    print(s.name,"new since my start:",len(new),[str(p) for p in new][:60])
    import sys
    if "go" in sys.argv:
        for p in new: (b/p).unlink()
        n=0
        for p in sorted(was):
            if not (b/p).exists() or md(b/p)!=md(s/p): n+=1; (b/p).parent.mkdir(parents=True,exist_ok=True); shutil.copy2(s/p,b/p)
        wasd={p.relative_to(s) for p in s.rglob("*") if p.is_dir()}
        for d in sorted((p for p in b.rglob("*") if p.is_dir() and p.relative_to(b) not in wasd),reverse=True):
            if not any(d.iterdir()): d.rmdir()
        print("  put back",n,"equal",all(md(b/p)==md(s/p) for p in was),len(was),"left over",len({p.relative_to(b) for p in b.rglob("*") if p.is_file()}-was))

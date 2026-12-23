"""kinds.py <tag>: sound kinds of every run in runs/zzb1, joined"""
import os,sys,shutil,subprocess
from collections import Counter
C=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\runs\zzb1"; U=r"..\kinds\%s"%sys.argv[1]; os.makedirs(U,exist_ok=True)
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\cool-golick-acf042"; K=set()
for f in sorted(os.listdir(C)):
    if ".run" not in f: continue
    shutil.copy(os.path.join(C,f),U); b=os.path.join(os.path.abspath(U),f)
    if f.endswith(".fpk"): subprocess.run(["dotnet","run","--no-build","-c","Release","--project",W+r"\tools\RunUnpack","--",b],check=True,capture_output=True); b=b[:-4]
    k={l.split("|")[1] for l in open(b,encoding="utf-8-sig") if l.startswith("yn|")}; K|=k; print(f[:30],len(k),"kinds")
open(r"..\kinds\%s.txt"%sys.argv[1],"w").write("\n".join(sorted(K))); print(sys.argv[1],"all",len(K))

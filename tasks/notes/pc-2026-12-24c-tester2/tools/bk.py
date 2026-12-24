import shutil,os,re,subprocess,sys
from pathlib import Path
o=Path("C:/ForestCopies/t54"); s=Path(os.path.expanduser("~"))/"AppData/LocalLow/SKS/TheForest"
print(sorted(p.name for p in s.iterdir()))
shutil.copytree(s/"0",Path("C:/ForestCopies/saves-backup-t54-start/0")); print("slots",sorted(p.name for p in (s/"0").rglob("Slot*") if p.is_dir()))
shutil.copytree("C:/ForestCopies/2/BepInEx/config",o/"config-start")
b=open("C:/ForestCopies/2/BepInEx/config/com.deter.forestoverlay.cfg",encoding="utf-8",errors="replace").read()
for l in b.splitlines():
    m=re.match(r"([^=#]+) = (.*)",l)
    if not m: continue
    k,v=m.groups()
    if re.search(r"token|key$|api.?key|secret",k,re.I) and not re.search("hot",k,re.I): print(k,"set" if v.strip() and len(v)>12 else ("empty" if not v.strip() else "short"))
    elif re.search(r"upload|send|RecordActors",k,re.I): print(k,"=",v[:30])
print(subprocess.run(["reg","export",r"HKCU\Software\SKS\TheForest",str(o/"reg-start.txt"),"/y"],capture_output=True,text=True).stdout.strip())
print(subprocess.run(["reg","query",r"HKCU\Software\SKS\TheForest"],capture_output=True,text=True).stdout.count("\n"))
r=subprocess.run(["reg","query",r"HKCU\Software\SKS\TheForest"],capture_output=True,text=True).stdout
print([l.strip() for l in r.splitlines() if "Resolution" in l or "Fullscreen" in l])

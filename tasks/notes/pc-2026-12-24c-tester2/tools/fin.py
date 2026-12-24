import lib; from lib import *; import shutil,filecmp,subprocess
print(str(G.call("game",{"action":"close"}))[-160:]); time.sleep(3)
o=Path("C:/ForestCopies/t54"); s=Path(os.path.expanduser("~"))/"AppData/LocalLow/SKS/TheForest/0"; b=Path("C:/ForestCopies/saves-backup-t54-start/0"); c=Path("C:/ForestCopies/2/BepInEx/config")
print(subprocess.run(["tasklist","/FI","IMAGENAME eq TheForest.exe","/FO","CSV","/NH"],capture_output=True,text=True).stdout.strip())
def diff(a,b): 
    A,B=[{str(p.relative_to(r)):p.read_bytes() for p in r.rglob("*") if p.is_file()} for r in(a,b)]; return sorted(k for k in set(A)|set(B) if A.get(k)!=B.get(k))
print("folder 0 vs start",diff(s,b)[:8]); d=diff(c,o/"config-start"); print("config differs",len(d),[k for k in d if "runs" not in k][:12])
shutil.copytree(c,o/"after-config"); shutil.copy("C:/ForestCopies/2/BepInEx/LogOutput.log",o/"LogOutput.log")

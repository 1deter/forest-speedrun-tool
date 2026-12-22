"""ldf.py <n>: builds fp/F.cs as FProbe<n> (FPa -> FP<n>) and loads it"""
import sys,subprocess,shutil,os,time
from nc import *
n=sys.argv[1]; O=os.path.abspath(r"..\fp"); d=O+r"\b"+n; os.makedirs(d,exist_ok=True)
s=open(O+r"\F.cs",encoding="utf-8-sig").read().replace("FPa","FP"+n); open(d+r"\F.cs","w",encoding="utf-8").write(s); shutil.copy(O+r"\FP.csproj",d)
if not os.path.exists(d+r"\out\FProbe"+n+".dll"):
    r=subprocess.run(["dotnet","build","-c","Release","-p:PName=FProbe"+n,"-o",d+r"\out","-v","q"],cwd=d,capture_output=True,text=True)
    if r.returncode: print("\n".join(sorted({l for l in r.stdout.splitlines() if "error" in l}))[:3000]); sys.exit(1)
if len(sys.argv)>2: print("built"); sys.exit()
PB="BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe."
print(R(["call static:System.Reflection.Assembly LoadFrom "+(d+r"\out\FProbe"+n+".dll").replace("\\","/"),"set "+PB+"_allTypes null","call "+PB+"_typeCache.Clear","call static:FP"+n+" On"])[-500:])

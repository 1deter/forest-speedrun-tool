"""ldr.py <n>: builds rprobe as RProbe<n> (class RDa -> RD<n>) and loads it into game 2"""
import sys,subprocess,shutil,os,b
n=sys.argv[1]; O=r"C:\ForestCopies\t23\rprobe"; d=O+r"\b"+n; os.makedirs(d,exist_ok=True)
s=open(O+r"\R.cs",encoding="utf-8-sig").read().replace("RDa","RD"+n); open(d+r"\R.cs","w",encoding="utf-8").write(s); shutil.copy(O+r"\Probe.csproj",d)
r=None if os.path.exists(d+r"\out\RProbe"+n+".dll") else subprocess.run(["dotnet","build","-c","Release","-p:PName=RProbe"+n,*(["-p:DefineConstants=ACTORS"+("%3BENEMYHIDE" if b"ReplayEnemies" in open(r"C:\ForestCopies\2\BepInEx\plugins\ForestOverlay.Practice.dll","rb").read()+open(r"C:\ForestCopies\2\BepInEx\plugins\ForestOverlay.dll","rb").read() else "")] if b"ActorReplica" in open(r"C:\ForestCopies\2\BepInEx\plugins\ForestOverlay.Practice.dll","rb").read() else []),"-o",d+r"\out","-v","q"],cwd=d,capture_output=True,text=True)
if r and r.returncode: print("\n".join(sorted({l for l in r.stdout.splitlines() if "error" in l}))[:3000]); sys.exit(1)
if len(sys.argv)>2: print("built"); sys.exit()
b.show(b.run("call static:System.Reflection.Assembly LoadFrom %s\nset BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null\ncall BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear"%(d+r"\out\RProbe"+n+".dll").replace("\\","/")))

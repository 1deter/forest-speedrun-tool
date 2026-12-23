"""alias.py <spot> <file part> <new id>: that run as the only one of a new spot with the same place"""
import sys,os,subprocess,shutil,glob
C=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay"; U=r"C:\Users\user\AppData\Local\Temp\claude\s\503665272237\scratchpad\un"
W=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\dazzling-ptolemy-086e34"
s,part,n=sys.argv[1:4]; f=[x for x in os.listdir(C+"\\runs\\"+s) if part in x][0]; b=f.replace(".fpk","")
raw=os.path.join(U,b); os.path.exists(raw) and os.remove(raw); shutil.copy(C+"\\runs\\%s\\%s"%(s,f),U)
if f.endswith(".fpk"): subprocess.run(["dotnet","run","--no-build","-c","Release","--project",W+r"\tools\RunUnpack","--",os.path.join(U,f)],check=True,capture_output=True)
d=open(raw,"rb").read(); assert b"anchor|"+s.encode() in d; os.makedirs(C+"\\runs\\"+n,exist_ok=True); open(C+"\\runs\\%s\\%s"%(n,b),"wb").write(d.replace(b"anchor|"+s.encode(),b"anchor|"+n.encode(),1))
t=[x for x in glob.glob(C+r"\segments\*.txt") if "= %s\n"%s in open(x).read()][0]; open(C+r"\segments\zz-%s.txt"%n,"w").write(open(t).read().replace(s,n)); print(raw,len(d))

"""swap.py <commit>: closes copy 3's own game (by the pid start3.py kept and its path), puts x3/dll/<commit> in, checks the copy"""
import sys,shutil,subprocess,hashlib,time
pid=open("../out/pid.txt").read().strip(); c=sys.argv[1]
q="$p=Get-Process -Id %s -ErrorAction SilentlyContinue; if($p -and $p.Path -eq 'C:\\ForestCopies\\3\\TheForest.exe'){Stop-Process -Id %s -Force -Confirm:$false; 'closed'}else{'not mine or gone'}"%(pid,pid)
print(subprocess.run(["powershell","-NoProfile","-Command",q],capture_output=True,text=True).stdout.strip()); time.sleep(3)
if c!="-":
    for f in ("ForestOverlay.dll","ForestOverlay.Practice.dll"):
        a,b=r"C:\ForestCopies\x3\dll\%s\%s"%(c,f),r"C:\ForestCopies\3\BepInEx\plugins"+"\\"+f; shutil.copy(a,b); print(f,hashlib.md5(open(b,"rb").read()).hexdigest()==hashlib.md5(open(a,"rb").read()).hexdigest())

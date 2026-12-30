# rst.py <label> [seconds]: steamlook, the running game's own restart script, what follows
import sys,subprocess; sys.path.insert(0,'scripts'); import e2e
lab=sys.argv[1]; sec=sys.argv[2] if len(sys.argv)>2 else "130"; O="C:/ForestCopies/t101/out/"
ps=["powershell","-NoProfile","-ExecutionPolicy","Bypass","-File"]
open(O+lab+"-look-before.txt","w").write(subprocess.run(ps+["tasks/notes/T-2645/steamlook.ps1"],capture_output=True,text=True).stdout)
w=subprocess.Popen(ps+["C:/ForestCopies/t101/watch.ps1",sec],stdout=open(O+lab+"-watch.txt","w"))
import time; time.sleep(4); g=e2e.Game(); up=g.mod("update")
for b in g.run("call %s %s.Relaunch"%(e2e.PLUGIN,up),errors_ok=True,timeout=20): print(b.lines,b.error)
w.wait(); print(open(O+lab+"-watch.txt").read())
open(O+lab+"-look-after.txt","w").write(subprocess.run(ps+["tasks/notes/T-2645/steamlook.ps1"],capture_output=True,text=True).stdout)

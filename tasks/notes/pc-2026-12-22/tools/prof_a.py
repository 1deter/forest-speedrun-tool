import sys,os,re,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
SP=open(os.path.join(os.path.dirname(os.path.abspath(__file__)),"SURF")).read(); CAVE="s-f2b06927450b"
D="BepInEx_Manager OverlayPlugin._host._modules[debugview]"
O=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\fervent-wing-232a50\tasks\notes\pc-2026-12-22\pr107-e10a144b-profiler-log.txt"
pos=os.path.getsize(q.LOG)
print(q.bridge(["set static:Cheats GodMode true","set %s._profilerExtraCfg.Value \"*::MoveNext, overlay::MoveNext, AstarPath::*, mutantController::*, spawnMutants::*\""%D,"set %s SpikeMs 10"%q.FT,"call %s.ToggleProfiler"%D])[-500:])
e=time.time()+70
while time.time()<e and not re.search(r"Game profiler: hooked",q.log_since(pos)): time.sleep(.5)
print([l[:300] for l in q.log_since(pos).splitlines() if "Game profiler" in l])
c=["wait 3",q.SPK]
for i in range(3): c+=["echo SURFACE %d"%(i+1),q.FR,"restart "+SP,"wait 6",q.SPK]
c+=["echo CAVE",q.FR,"restart "+CAVE,"wait 8",q.SPK]
q.bridge(c,110); time.sleep(1)
open(O,"w",encoding="utf-8").write(q.log_since(pos)); print(O)

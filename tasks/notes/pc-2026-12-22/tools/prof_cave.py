import sys,os,time; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
O=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\fervent-wing-232a50\tasks\notes\pc-2026-12-22\pr107-e10a144b-profiler-log.txt"
pos=os.path.getsize(q.LOG)
q.bridge([q.SPK,"echo CAVE QUICK",q.FR,"restart s-f2b06927450b","wait 12",q.SPK,"wait 18"],110); time.sleep(1)
t=q.log_since(pos); open(O,"a",encoding="utf-8").write("\n===== the cave again, now a quick load =====\n"+t)
print("\n".join(l[:1800] for l in t.splitlines() if "Spikes:" in l or "in place: done" in l or "Game profiler" in l))

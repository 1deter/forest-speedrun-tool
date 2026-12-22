"""load.py <slot>: title -> slot, waits until playable"""
import sys,re,time,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
t=q.bridge(["type TitleScreen"]); h=re.search(r"(#-?\d+)  TitleSceneMain",t).group(1)
q.bridge(["call %s TitleScreen.OnLoad"%h,"wait 1","call %s TitleScreen.OnSlotSelection %s"%(h,sys.argv[1])])
time.sleep(4)
for _ in range(60):
    try: t=q.bridge(["get static:TheForest.Utils.LocalPlayer ScriptSetup.pmControl.ActiveStateName"],60)
    except SystemExit: t=""
    if '"' in t: break
    time.sleep(0.4)
print(t[-200:]); time.sleep(1)
t0=time.time()
while time.time()-t0<25 and "LoadCam" in q.bridge(["type Camera"],60): time.sleep(.4)
print("load screen gone after %.1f s"%(time.time()-t0)); time.sleep(1.5)

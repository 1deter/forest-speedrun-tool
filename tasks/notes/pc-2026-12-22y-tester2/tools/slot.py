"""slot.py [n]: from the title, loads the slot; waits until the player is in the world"""
import sys,re,time,b
n=sys.argv[1] if len(sys.argv)>1 else "4"
t="\n".join(x for _,l in b.run("type TitleScreen",30) for x in l); m=re.search(r"#(\d+)",t)
h="#"+m.group(1); b.run("call %s TitleScreen.OnLoad\nwait 1\ncall %s TitleScreen.OnSlotSelection %s"%(h,h,n),40)
t0=time.time()
while time.time()-t0<90:
    time.sleep(1.5)
    try: s=" / ".join(x for _,l in b.run("status",60) for x in l)
    except SystemExit: continue
    if "TitleScene" in s or "not found" in s: continue
    g=" ".join(x for _,l in b.run("get static:TheForest.Utils.Scene FinishGameLoad",60) for x in l)
    if "= True" in g: time.sleep(2); break
print(round(time.time()-t0),"s",s[:500])

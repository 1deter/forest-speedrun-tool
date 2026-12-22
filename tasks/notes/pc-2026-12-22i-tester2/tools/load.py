"""load.py [slot]: title -> slot, waits until the player exists"""
import sys,re,time,b,quick
s=sys.argv[1] if len(sys.argv)>1 else "4"
r=b.run("type TitleScreen",30); t=" ".join(x for _,l in r for x in l); print(t[:300])
h=re.search(r"#\d+",t).group(0)
b.run("call %s TitleScreen.OnLoad\nwait 1\ncall %s TitleScreen.OnSlotSelection %s"%(h,h,s),30)
for i in range(22):
    time.sleep(3)
    try: t=" ".join(x for _,l in b.run("player",20) for x in l)
    except SystemExit: continue
    if "ERROR" not in t and "error" not in t and re.search(r"-?\d+\.\d",t): print(i*3,"s",t[:300]); break
else: print("not in after 66 s",t[:300])

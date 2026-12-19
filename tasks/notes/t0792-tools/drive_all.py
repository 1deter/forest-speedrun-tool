# T-0792: P12a to n a side at sites 1-3, 5-11 (tool = the run file alone v0.24.480 Dev; vanilla = sampler only)
import os,sys,json,subprocess,time
WT=r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\agent-a293f9e6cf6347379"
DRV=os.path.join(WT,"scripts","parity-drive-t0792.py"); SIDE=os.path.join(WT,"scripts","parity-side.py")
OUT=os.path.join(os.environ["LOCALAPPDATA"],"ForestOverlay","parity-t0792")
SITES=[1,2,3,5,6,7,8,9,10,11]
env=dict(os.environ,T0792_HEAVIES="2",PYTHONIOENCODING="utf-8")
def log(*a):
    s=time.strftime("%H:%M:%S ")+" ".join(str(x) for x in a); print(s,flush=True)
def counts(side):
    c={s:0 for s in SITES}
    try:
        for line in open(os.path.join(OUT,"p12-drive.jsonl"),encoding="utf-8"):
            d=json.loads(line)
            if d.get("side")==side and d.get("site") in c and d.get("file"): c[d["site"]]+=1
    except OSError: pass
    return c
def drv(args):
    t=time.time()
    r=subprocess.run([sys.executable,DRV,"P12a"]+args+["--control-hold","7","--out",OUT],env=env,capture_output=True,text=True,encoding="utf-8",errors="replace")
    tail=[l for l in r.stdout.splitlines() if "control:" in l or "stopped" in l or "parity-drive:" in l]
    log("rc",r.returncode,"%.0fs"%(time.time()-t)," | ".join(tail)[:400], r.stderr.strip()[-300:])
    return r.returncode
def tool(per_site,budget_s):
    t0=time.time(); n=int(time.time())%100000*10
    while time.time()-t0<budget_s:
        c=counts("tool"); need=[s for s in SITES if c[s]<per_site]
        if not need: break
        log("tool counts",c)
        for s in sorted(need,key=lambda s:c[s]):
            if time.time()-t0>budget_s: break
            n+=1; drv(["--side","tool","--site",str(s),"--category","any-newgame-test","-n","1","--start",str(n)])
    log("tool done",counts("tool"))
def vanilla(per_site,budget_s):
    t0=time.time(); n=int(time.time())%100000*10; fails=0
    while time.time()-t0<budget_s and fails<4:
        c=counts("vanilla"); need=[s for s in SITES if c[s]<per_site]
        if not need: break
        low=min(c[s] for s in need); pick=[s for s in need if c[s]==low] if len(need)>3 else need
        log("vanilla counts",c,"aim",pick)
        n+=1; rc=drv(["--side","vanilla","--site",",".join(str(s) for s in pick),"-n","1","--start",str(n)])
        fails=fails+1 if rc else 0
    log("vanilla done",counts("vanilla"))
if __name__=="__main__":
    what,per,budget=sys.argv[1],int(sys.argv[2]),float(sys.argv[3])*60
    if what=="tool": tool(per,budget)
    elif what=="vanilla":
        r=subprocess.run([sys.executable,SIDE,"vanilla"],capture_output=True,text=True); log("side vanilla rc",r.returncode,r.stdout.strip()[-200:],r.stderr.strip()[-200:])
        if r.returncode==0:
            try: vanilla(per,budget)
            finally:
                r=subprocess.run([sys.executable,SIDE,"tool"],capture_output=True,text=True); log("side tool rc",r.returncode,r.stdout.strip()[-200:],r.stderr.strip()[-200:])

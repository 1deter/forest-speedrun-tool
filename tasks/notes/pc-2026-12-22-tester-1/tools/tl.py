"""tl.py <tag> <case...>: like before.py, but the restart does not hold the queue; a timeline from the restart on, compressed to its changes"""
from stag import *
s=open("BASE").read(); T="get static:UnityEngine.Time time"; PR="BepInEx_Manager OverlayPlugin._host._modules[practice].BridgeRestart"
FALL=["tp 428 103.5 -4","wait 1.45"]; BOMB=["call %s Stats.Explosion 5"%LP]; HIT=["call %s Stats.hitFromEnemy 8"%LP]
TR={"none":[],"fall":FALL,"bomb":BOMB,"hit":HIT}
IDLE="call BepInEx_Manager OverlayPlugin._host._modules[practice].BridgeRestart"
def run(tag,cases,how=None,after=None,n=16):
    out=open("../notes/timeline-%s.txt"%tag,"a",encoding="utf-8")
    def say(x): print(x,flush=True); out.write(x+"\n")
    for c in cases:
        k,d=re.match(r"([a-z]+?)([\d.]*|ref)$",c).groups(); ref=d in("","ref") and k!="none"; say("== "+c); p=os.path.getsize(q.LOG)
        go=[] if ref else ["wait %s"%(d or 0)]+(how or ["call "+PR+" "+s])
        t=q.bridge(["restart "+s,"wait 1.2",T]+TR[k]+[T]+go+[x for i in range(n) for x in [T]+READ+(["shot tl-%s-%s"%(tag,c.replace(".",""))] if i==3 else [])+["wait %s"%(.02 if i<10 else .25)]]+(after or [])+["wait 1.5"])
        b=q.blocks(t); ts=[float(re.search(r"= ([\d.]+)",r[0]).group(1)) for c2,r in b if c2==T]; t0=ts[1]
        last=None; keep=("clamp","CanJump","jumpLand","cool","walk","run","look","isExplode","down","dmgFSM","fpOn","L1","L2","L3","L4","vel","pos")
        for tt,d2 in zip(ts[2:],vals(t)):
            cur={x:d2.get(x) for x in keep}
            for x in("L1","L2","L3","L4","look"):
                try: cur[x]="%.2f"%float(cur[x].split()[0])
                except Exception: pass
            for x in("vel","pos"): cur[x]=re.sub(r"(\.\d)\d*",r"\1",cur[x] or "")
            ch={x:v for x,v in cur.items() if last is None or v!=last[x]}
            if ch: say("  %5.2f s: %s"%(tt-t0,fmt(ch)))
            last=cur
        for l in q.log_since(p).splitlines():
            if re.search(r"in place: done",l) : say("  log: "+re.sub(r"^.*(place: done in \d+ ms)",r"\1",l)[:140]+" ... "+"; ".join(re.findall(r"[^|]*(?:ended|walk speed back|not ended|stagger)[^|]*",l))[:200])
            elif "Exception" in l: say("  "+l[:200])
if __name__=="__main__": run(sys.argv[1],sys.argv[2:])

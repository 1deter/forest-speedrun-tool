"""pf.py <hold> [n]: failing case with a probe batch running through the clicks"""
from ax import *
import threading
MC="static:TheForest.Utils.Scene MutantControler"; PS="static:ForestOverlay.Game.ReplayEnemies _pool._spawned.Count"; T="static:UnityEngine.Time realtimeSinceStartup"
def one(h):
    R(["restart zzt119w","wait 6"]); p=pos(); key(F2); time.sleep(.5); R(["select zzt119w","tab practice","wait .4"]); has_watch() or ck(700,207); time.sleep(.3); assert has_watch()
    out=[]; c=[]
    for _ in range(int(os.environ.get("N","420"))): c+=["get "+T,"get %s.activeCannibals.Count"%MC,"get %s.setupBreak"%MC,"get "+PS,"get BepInEx_Manager OverlayPlugin._host._modules[practicerun]._camOn","get static:ForestOverlay.Game.EnemyKeeper Restoring"]
    th=threading.Thread(target=lambda: out.append(q.bridge(c,90))); th.start(); time.sleep(.4)
    ck(800,510); time.sleep(h); key(F2); time.sleep(.35); ck(871,506); th.join()
    v=re.findall(r"^\S.*? (?:= |error: )(.*?)(?:  \(|$)",out[0],re.M); rows=[]; vals=[l for l in out[0].splitlines() if l and not l.startswith((">","<","__"))]
    # walk the log: bridge lines and events in order
    t=q.log_since(p); tm={}; cur=None
    for m in re.finditer(r"> #(\d+) get static:UnityEngine.Time realtimeSinceStartup\r?\n.*?= ([\d.]+)",out[0]): tm[m.group(1)]=float(m.group(2))
    st=re.findall(r"realtimeSinceStartup\r?\n.*?= ([\d.]+).*?activeCannibals.Count\r?\n(.*?)\r?\n.*?setupBreak\r?\n(.*?)\r?\n.*?_spawned.Count\r?\n(.*?)\r?\n.*?_camOn\r?\n(.*?)\r?\n.*?Restoring\r?\n(.*?)\r?\n",out[0],re.S)
    last=None; t0=float(st[0][0]); f=lambda s:(re.search(r"= (\S+)",s) or [0,"?"])[1]
    ev=[]
    for a,b,c_,d,e,g in st:
        k=(f(b),f(c_),f(d),f(e),f(g))
        if k!=last: ev.append((float(a)-t0,"active %s setupBreak %s pool %s replay %s restoring %s"%k)); last=k
    now=0; LS=t.splitlines()
    for l in LS:
        m=re.search(r"#(\d+) get static:UnityEngine.Time realtime",l)
        if m and m.group(1) in tm: now=tm[m.group(1)]-t0
        elif "Bridge #" not in l and re.search("SetupHold|EnemyKeeper|Savestate after|Replay actor|camera: (on|off)|xception",l): ev.append((now,"LOG "+l.split("] ",1)[-1][:200]))
    print("== samples",len(st),"over %.2f s"%(float(st[-1][0])-t0)); 
    for a,b in sorted(ev,key=lambda e:e[0]): print("%6.3f %s"%(a,b))
    time.sleep(1); print("end count",G(AC+".Count"))
if __name__=="__main__": one(float(sys.argv[1]))

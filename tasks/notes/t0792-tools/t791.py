# T-0791: the player's place at control, tool starts; mode d = as shipped (x3), l = FastForward 1 for the last game seconds, h = x1.5 all the way
import os,sys,time,re,json
import br
from exp import path,SD
NG="static:ForestOverlay.Game.NewGameStart"
def val(out,name):
    m=re.search(re.escape(name)+r" = ([-\w.]+)",out); return m.group(1) if m else None
def state():
    try: return open(os.path.join(SD,"state.txt"),encoding="utf-8").read()
    except OSError: return ""
def one(tag,n,marker,mode,switch_tsl=13.5,cap=0):
    path(tag,n)
    prev=re.search(r"file=(\S*)",state()); prev=prev.group(1) if prev else ""
    pre=["set %s FastForward %s"%(NG,"1.5" if mode=="h" else "3")]
    br.run(pre+["newrun any-newgame-test Normal "+marker],timeout=60,poll=0.05)
    sw=None; capped=False; t0=time.time()
    while time.time()-t0<90:
        st=state()
        f=re.search(r"file=(\S*)",st); f=f.group(1) if f else ""
        if f and f!=prev and "control=true" in st.replace(" ","").lower(): break
        if cap and not capped and f and f!=prev:
            br.run(["set static:UnityEngine.Application targetFrameRate %d"%cap],timeout=20,poll=0.03); capped=True
        if mode=="l" and sw is None and f and f!=prev:
            o=br.run(["get static:UnityEngine.Time timeSinceLevelLoad","get static:Clock planecrash"],timeout=20,poll=0.03)
            tsl=val(o,"timeSinceLevelLoad"); pc=val(o,"planecrash")
            if tsl and pc=="False" and float(tsl)>=switch_tsl:
                o2=br.run(["set %s FastForward 1"%NG,"get static:UnityEngine.Time timeSinceLevelLoad"],timeout=20,poll=0.03)
                sw=(float(tsl),val(o2,"timeSinceLevelLoad"))
        else: time.sleep(0.1)
    time.sleep(6.5)
    o=br.run(["get player Transform.position.x","get player Transform.position.y","get player Transform.position.z","get static:TheForest.Utils.LocalPlayer FpCharacter.prevVelocity",
              "get static:UnityEngine.Time timeSinceLevelLoad","get static:TheForest.Utils.Scene MutantControler.activeCannibals.Count","get %s FastForward"%NG],timeout=30)
    st=state(); f=re.search(r"file=(\S*)",st).group(1)
    ctl=None
    try:
        for line in open(os.path.join(SD,"tool",f),encoding="utf-8"):
            if '"what"' in line[:40] and '"control"' in line[:60]: ctl=json.loads(line)["detail"]
    except OSError: pass
    rec={"tag":tag,"n":n,"marker":marker,"mode":mode,"cap":cap,"switch_tsl":switch_tsl,"switch":sw,"x":val(o,"position.x"),"y":val(o,"position.y"),"z":val(o,"position.z"),"pv":val(o,"prevVelocity"),"cannibals":val(o,"activeCannibals.Count"),"file":f,"control":ctl}
    print(json.dumps(rec)); open("t791.jsonl","a").write(json.dumps(rec)+"\n")
import importlib.util
spec=importlib.util.spec_from_file_location("pd",r"C:\Users\user\Documents\Claude\forest-speedrun-tool\.claude\worktrees\agent-a293f9e6cf6347379\scripts\parity-drive.py"); pd=importlib.util.module_from_spec(spec); spec.loader.exec_module(pd)
G=pd.Game(pd.DEFAULT_GAME,log=lambda *a: None)
def relaunch():
    G.close(); time.sleep(1.5)
    G.launch()
    t0=time.time()
    while time.time()-t0<120:
        st=state()
        if "scene=TitleScene" in st: break
        time.sleep(0.5)
    time.sleep(4)
    # the bridge answers?
    br.run(["status"],timeout=60)
if __name__=="__main__":
    tag,n0,marker=sys.argv[1],int(sys.argv[2]),sys.argv[3]
    for i,mode in enumerate(sys.argv[4]):
        relaunch()
        one(tag+mode,n0+i,marker,"l" if mode=="m" else mode,switch_tsl=14.6 if mode=="m" else 13.5)
    G.close()

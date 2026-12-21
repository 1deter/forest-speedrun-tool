"""periodic.py <label> <out>: frames >= 20 ms over 6 s in several states (+ GC count), fresh launch, Slot 1 loaded"""
import sys,re,os; sys.path.insert(0,os.path.dirname(os.path.abspath(__file__)))
import quick as q
out=open(sys.argv[2],"a",encoding="utf-8"); GC="call static:System.GC CollectionCount 0"
LP="static:TheForest.Utils.LocalPlayer"
def look(name,pre):
    q.bridge(pre+["wait 3"]); pos=os.path.getsize(q.LOG)
    t=q.bridge([q.SPK,GC,q.FR,"wait 6",q.FR,GC,q.SPK]); n=[int(x) for x in re.findall(r"(?:frameCount = |CollectionCount\(.*?\) returned )(\d+)",t)]
    f=[]
    import time; time.sleep(.5)
    ls=re.findall(r"Spikes: .*",q.log_since(pos))
    if ls: f=[(int(b),int(a)) for a,b in re.findall(r"(\d+) ms \(frame (\d+)\)",ls[-1])]
    s="%s | %-42s | %s frames/6 s, GC +%s | %s"%(sys.argv[1],name,n[2]-n[1] if len(n)>3 else n,n[3]-n[0] if len(n)>3 else "?"," ".join("+%d:%d"%(a-(n[1] if len(n)>1 else 0),b) for a,b in f if b>=20) or "none")
    print(s,flush=True); out.write(s+"\n"); out.flush()
q.bridge(["set "+q.FT+" SpikeMs 10"])
look("surface, spot current (go), no restore",["tp 428 78.48 -4","wait 1","go s-ccc913b05e0d"])
look("surface, plain restore, no spot restart",["restore yv-surf"])
look("the same after the enemies are removed?",["wait 1"])

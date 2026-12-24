"""zl.py: T-1226 steps 2, 4, 5 on the main install: spots, probe, Snap and compare"""
from rbar import *
O=r"C:/Users/user/AppData/Local/Temp/claude/s/851094846280/scratchpad/z"; DLL=O+"/../mp/zp/out/Zp1.dll"
PR="BepInEx_Manager OverlayPlugin._host._modules[practice]"; BR="BepInEx_Manager OverlayPlugin._host._modules[bridge]"
SEG=os.path.join(os.path.dirname(q.DIR),"segments"); LG=q.LOG
SP={"zz3":(250,-48),"zz7":(650,-48)}
def spots(keep=()):
    t=""
    for i,(a,b) in SP.items():
        t+="[segment]\nid       = %s\nname     = %s\ncategory = zz\nspawn    = %d 95.05 -693 270 0\nstart    = box %d 95 -693 3 60 3\nend      = box %d 95 -693 3 200 30\n%s\n"%(i,i,a,a,b,"keep     = loaded\n" if i in keep else "")
    open(os.path.join(SEG,"zz-far.txt"),"w").write(t); R(["call %s.Reload"%PR])
def z(*l,t=60,show=True):
    o=R(list(l),t)
    if show:
        for x in o.splitlines():
            if re.search(r"returned|error|exception",x,re.I): print("   ",x[:200])
    return o
def probe(): z("call static:System.Reflection.Assembly LoadFrom "+DLL,"set %s._probe._allTypes null"%BR,"call %s._probe._typeCache.Clear"%BR,show=False); print(z("call static:Zp1 Gy 250 -693","call static:Zp1 Gy 650 -693",show=False)[-300:])
def cheat(): R(["set static:Cheats %s true"%c for c in ("GodMode","InfiniteEnergy","NoEnemies","Creative")])
def snap(n): z("call static:Zp1 Snap %s/%s.txt"%(O,n))
def rd(n): return {l.split("|")[0]:l.split("|")[1:] for l in open(O+"/%s.txt"%n).read().splitlines()}
def diff(a,b):
    A,B=rd(a),rd(b); d=[k for k in B if A.get(k,[0]*4)[1:3]!=B[k][1:3]]; print("== %s -> %s: %d of %d zones differ"%(a,b,len(d),len(B)),[(A[k][0],A[k][1],A[k][2][:20],"->",B[k][1],B[k][2][:20],A[k][3],B[k][3]) for k in d[:4]],flush=True); return d
def mark(): return os.path.getsize(LG)
def since(m,pat="far views|xception|not all|not put back|Replay camera|a save during"):
    f=open(LG,"rb"); f.seek(m); [print("  LOG",l[24:260]) for l in f.read().decode("utf-8","replace").splitlines() if re.search(pat,l) and "Bridge #" not in l]
def rec(i):
    a,b=SP[i]; z("select "+i,"go "+i,"wait 3","call static:Zp1 Go %d -693 25"%(b-3),show=False); m=mark(); time.sleep((a-b)/25.+1.5)
    f=open(LG,"rb"); f.seek(m); print(re.findall(r"finished in \S+",f.read().decode("utf-8","replace")))
def on(): return G(M+"._camOn")
def watch(): R(["call %s.ToggleReplayCamera"%M,"wait 2"]); print("cam",on(),"T",G(M+"._clock.T"),"of",G(M+"._clock.Duration"),"paused",G(M+"._clock.Paused"))
def play(v=False): R(["set %s._clock.Paused %s"%(M,str(v).lower())])
def seek(t): R(["set %s._camSnap true"%M,"set %s._clock.T %.2f"%(M,t)])
def esc(): R(["call %s.ToggleReplayCamera"%M])
def reload_():
    sys.path.insert(0,r"C:/Users/user/AppData/Local/Temp/claude/s/851094846280/scratchpad/cam"); import g as _g; e=_g.e2e; t=e.Context(e.Game(),e.Log(),None); e.to_title(t); e.load_slot(t,1); cheat()
def fe(a,b):
    A,B=rd(a),rd(b); print("   never-used plants (FE) turned used: %d zones"%sum(x[2].count("FE")!=B[k][2].count("FE") for k,x in A.items()))

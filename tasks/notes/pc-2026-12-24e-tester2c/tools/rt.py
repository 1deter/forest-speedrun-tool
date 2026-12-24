from lib import *; import shutil
A="OverlayPlugin._host._modules[practice]._library.All"
n=int(G.get(P,A+".Count"))
i=next(k for k in range(n) if G.get(P,"%s[%d].Id"%(A,k))=="newgame-e2e-new-game")
r=re.search(r'"([0-9a-f]{8})"'," ".join(G.run("call %s %s[%d].RouteFingerprint"%(P,A,i))[0].lines)).group(1)
d=Path("C:/ForestCopies/2/BepInEx/config/ForestOverlay/runs/newgame-e2e-new-game"); h=Path("C:/ForestCopies/t56/held"); f=d/"20261224_062819_180.558.run.fpk"
if f.exists(): shutil.copy(f,h/f.name); f.unlink()
b=Path("C:/ForestCopies/t56/run1.bin").read_bytes(); assert b.count(b"route|bbbe9db7")==1
(d/"20261224_062819_180.558.run").write_bytes(b.replace(b"route|bbbe9db7",b"route|"+r.encode())); print("route",r)

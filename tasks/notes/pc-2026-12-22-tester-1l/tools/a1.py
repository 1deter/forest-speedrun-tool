import mk; from z import *
R(["tp 428 78.48 -4 90","wait 2","call %s Inventory.Equip 80 false"%LP,"wait 2"])
i=mk.mk("t153",[],None); print("spot",i); open("SPOT153","w").write(i)
D=r"C:\Program Files (x86)\Steam\steamapps\common\The Forest\BepInEx\config\ForestOverlay\segments"
import glob
for f in glob.glob(D+r"\*.txt"):
    b=open(f,encoding="utf-8-sig").read()
    if i in b: print(f); print(b[b.index(i)-30:][:700])
print(R(["ls"])[-300:]); S("a1",w=1000); print(R([q.HELD])[-160:])

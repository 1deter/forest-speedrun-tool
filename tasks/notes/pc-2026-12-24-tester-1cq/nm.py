"""nm.py: official new game (run file alone); the map found, its first cell; walk; save, title, load, walk on; end at the cave door"""
from h import *
D="C:/Users/user/AppData/Local/Temp/claude/s/499020143632/scratchpad/mp/out/Mp1.dll"; O="C:/Users/user/AppData/Local/Temp/claude/s/499020143632/scratchpad/mp/"
def lg(p,rx): return [x[:230] for x in log(p,rx)]
R(["call static:System.Reflection.Assembly LoadFrom "+D,"set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear"])
c=lambda: re.findall(r'returned "(cave[^"]*)',R(["call static:Mp1 Count"])); dump=lambda n: "call static:Mp1 Dump %snm_%s.txt"%(O,n)
p0=os.path.getsize(q.LOG); print("before",c()); t=R(["call static:TheForest.Utils.LocalPlayer Inventory.AddItem 196 1 true false null"]+sum([["wait .25",dump(i)] for i in range(14)],[]),40)
print("map given, full/part corners:",re.findall(r'returned "(\d+ full, \d+ part)',t),c()); key("32"); time.sleep(1.8); S("nm_map",None,900,.05); key("32"); time.sleep(1)
R(["axis Vertical 1 3","wait 3.2"]); print("walked",P(),c())
print("\n".join(lg(p0,"xception|Run mode|Performance patch 'CaveMap")))

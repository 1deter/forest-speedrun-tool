from bb0 import *
O=r"C:/Users/user/AppData/Local/Temp/claude/s/247135583275/scratchpad/live"; os.makedirs(O,exist_ok=True)
def X(c): return R(["call static:RD2%s"%c])
def load(): print(R(["call static:System.Reflection.Assembly LoadFrom C:/Users/user/AppData/Local/Temp/claude/s/247135583275/scratchpad/probe/out/RProbe2.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null","call BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._typeCache.Clear"])[-500:])
def dump(n):
    X("Uw Dump %s/%s.txt"%(O,n)); return S(n,w=900)
def rows(n): return [l for l in open(O+"/%s.txt"%n,encoding="utf-8").read().split("\n") if l.strip()]
def strip(l): return re.sub(r"#-?\d+","",l)

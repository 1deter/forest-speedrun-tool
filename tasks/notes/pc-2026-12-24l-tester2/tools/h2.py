from k4 import *
def dllA(): dll9(); R_("call static:System.Reflection.Assembly LoadFrom C:/ForestCopies/t64/probeA/out/FpA.dll","set BepInEx_Manager OverlayPlugin._host._modules[bridge]._probe._allTypes null")
def flat(n,rad=150): said(R_("call static:FpA Flat %s/%s.txt %s"%(BD,n,rad))[0]); return open(BD+"/%s.txt"%n,encoding="utf-8").read()
if __name__=="__main__":
    dllA(); print(on_()); print(flat("flat")[:5000]); R_("shot flat"); shots(Path(BD),["flat"])

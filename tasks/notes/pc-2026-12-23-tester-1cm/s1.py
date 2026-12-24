from rw import *
from t2b import stack
I="BepInEx_Manager OverlayPlugin._host._modules[inputs]."
def defaults(): print(R(["set %s_xCfg.Value -1"%I,"set %s_yCfg.Value -1"%I,"set %s_onlyPressed.Value false"%I,"set %s_pitchCfg.Value 48"%I])[-200:])
def view(free):
    # _view: read; V toggles
    if (G(M+"._view") not in ("0","False","Player"))!=free: key(SC["v"]); time.sleep(.5)
    return G(M+"._view")
if __name__=="__main__":
    defaults(); print("view",G(M+"._view"))
    ns=[]
    for i in (0,1):
        for x in (1501,1117):
            pt(x,1018); time.sleep(.4); n="s1_%d_%d"%(i,x); S(n,(380,680,1660,1080),1280); ns.append(n)
        print(G(M+"._view"),G(I+"_blockRect")); key(SC["v"]); time.sleep(.6)
    stack(ns,"s1a")

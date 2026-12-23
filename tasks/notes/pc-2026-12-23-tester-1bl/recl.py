"""recl: rec2(spot, acts, tag): timed acts, grabs on the recorder's clock, saves shots at fr/<tag>, times printed on that clock"""
from lt import *
EL="BepInEx_Manager OverlayPlugin._host._modules[runtimer].Run.Recorder.Elapsed"
K=lambda c,h=.08:(lambda:key(c,h)); B=lambda *c:(lambda:R(list(c)))
def el(): a=time.time(); v=float(G(EL)); return (a+time.time())/2-v
def rec2(spot,pre,acts,tag,end="tp 900 90 900"):
    R(["set static:Cheats GodMode true","select "+spot,"restart "+spot,"wait 1.5"]+pre); centre(); p=os.path.getsize(q.LOG)
    key("11",.15); off=el(); g=Grab(); t0=time.time(); T={}
    for at,n,f in acts:
        time.sleep(max(0,t0+at-time.time())); T[n]=round(time.time()-off,2); f()
    off2=el(); g.end(tag,off); print(T,"clock drift %.3f"%(off2-off)); R([end,"wait 1.2"])
    print("\n".join(x[:230] for x in log(p,"Replay|finished|run saved|xception|rror|Run ")))
    import json; json.dump(T,open(tag+".json","w"))

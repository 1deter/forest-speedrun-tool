from z import *
RC="BepInEx_Manager OverlayPlugin._host._modules[runtimer]"; M_=17+0
def slots(n=33):
    t=R(["get %s._actors._slots[%d].Go"%(RC,i) for i in range(n)]+["get %s._actors.Following"%RC,"get %s.Run.Recorder.Elapsed"%RC])
    return [x[:46] for x in re.findall(r" = (.*)",t) if not x.startswith("null")]
def cannibals():
    return R(["get static:TheForest.Utils.Scene MutantControler.activeCannibals.Count"])
if __name__=="__main__":
    print(slots(24)); print(cannibals()[-250:]); print(P())
    n=int(re.search(r"Count = (\d+)",cannibals()).group(1)); print(re.findall(r"= (.*)",R([x for i in range(min(n,14)) for x in("get static:TheForest.Utils.Scene MutantControler.activeCannibals[%d].name"%i,"get static:TheForest.Utils.Scene MutantControler.activeCannibals[%d].transform.position"%i)])))

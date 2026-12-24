import sys; W=sys.argv[1:]
from an import *
def phase(spot,tag,off=False,secs=60):
    if on(): esc("wait 1")
    m=mark(); R("tab close","select "+spot,"go "+spot,"wait 2"); watch()
    R("set %s %s._camView Free"%(P,M),"wait .3","call %s %s._replayCam.Place 690,110,-693 18 270"%(P,M),"wait .3")
    if off: print("  hooks off:",z("call static:ForestOverlay.Game.ReplayAnimals Back",show=False))
    put(); R("shot %s0"%tag); print(z("call static:An3 Rec %s/%s.an %s 90"%(O,tag,secs),show=False)); time.sleep(secs+1.5); R("shot %s1"%tag); print("T",T(),"paused",g(C+".Paused")); shot(tag+"0",tag+"1"); esc("wait 1"); since(m,"live animals|xception|actors")
if __name__=="__main__": phase(W[0],W[1],len(W)>2)

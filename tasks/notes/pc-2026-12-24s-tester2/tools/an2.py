from an import *
m=mark(); R("tab close","select e2e-hitC","go e2e-hitC","wait 2"); watch(); R("set %s %s._camView Free"%(P,M),"wait .3","call %s %s._replayCam.Place 690,110,-693 18 270"%(P,M)); put()
def rec(tag,n):
    z("call static:An3 Rec %s/%s.an %s 60"%(O,tag,n),show=False); time.sleep(n+1.2)
rec("tgH",10); print(z("call static:ForestOverlay.Game.ReplayAnimals Back",show=False)); time.sleep(.5); rec("tgB",10); esc("wait .5"); rec("tgE",5); since(m,"live animals|xception")

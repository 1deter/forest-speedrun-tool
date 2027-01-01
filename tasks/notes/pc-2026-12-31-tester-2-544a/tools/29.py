relight(); cave(); wc(); look("29-x"); end(); g.run("wait 1")
g.run(*s.STASH); cave(); show("put away: burning",burns(),loose()); r.shot("29-away"); wc(); s.view(r,"Free"); p=vals("get %s._replayCam.Camera.transform.position"%RU); turn("29-same-turn"); show("free cam at",p,"runner view",vals("get %s._camView"%RU)); 
s.view(r,"FirstPerson"); s.view(r,"Free"); show("then",vals("get %s._replayCam.Camera.transform.position"%RU)); turn("29-fp-turn"); end()
wc(); s.view(r,"Free"); p=vals("get %s._replayCam.Camera.transform.position"%RU); turn("29-second-turn"); show("free cam at",p); end()

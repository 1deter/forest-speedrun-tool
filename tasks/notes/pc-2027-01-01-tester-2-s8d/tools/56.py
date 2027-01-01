# the run: pot already on the fire at the start, one thing in, a second put in during the run, his view on it
t0=time.time(); SQ="e2e-r33-stew"; BB.clean(r)
def ready(r):
    BB.must(r,"Fire",*FA); BB.light(r,*FA); show("pots",put_pot()); g.run(R33.home(r),"wait 0.5"); return []
def m_(n): return (0,lambda r,o:S.moment(r,o,n),None)
def add_(rot,key): return (0,lambda r,o:(ingredient(rot),o.__setitem__(key,[q[-1] for q in potinfo()])),None)
o=S.film(r,SQ,[(1.5,lambda r,o:view_(),None),(0,("wait 1",),None),m_("st-empty"),add_(False,"one"),m_("st-one"),add_(True,"two"),m_("st-two"),(0,("wait 1",*S.tilt(20),"wait 1"),None),m_("st-off")],state={"hands":True,"prepare":ready})
show({k:round(v["t"],2) for k,v in o["at"].items()},"children",o.get("one"),o.get("two"),"s",round(time.time()-t0)); show([l[-150:] for l in o["said"]])

from g10 import *
RA="static:ForestOverlay.Game.ReplayAnimals"
Z=lambda c:R([c]).split("returned")[-1].split("\n")[0].strip()[:400]
def pos(o): 
    m=re.search(r"\(?(-?[\d.]+), ?(-?[\d.]+), ?(-?[\d.]+)",G(o+" Transform.position")); return tuple(map(float,m.groups())) if m else None
def trio(tag,do=None):
    """same camera, paused: hidden / hiding stopped / hidden again"""
    S(tag+"H",w=900,wait=.4); R(["call %s Back"%RA]); S(tag+"S",w=900,wait=.4); R(["call %s Hide null"%RA]); S(tag+"H2",w=900,wait=.4)
if __name__=="__main__":
    if on(): esc()
    R(["go e2e-hitC","wait 1","tab close"]); 
    for k in("deer","boar","rabbit"): Z("call static:An6 Put %s %d -686"%(k,646+3*("deer","boar","rabbit").index(k)))
    R(["call %s.ToggleReplayCamera"%PM,"wait 1"]); seek(5,"true"); free(650,97,-690,10,0); print("T",G(CK+".T"),"held",G(RA+" Count"))
    print(R(["find ForestOverlay_Actor_animal"])[-900:])
    print("lit",Z("call static:An6 List 14"))
    trio("p1")
    print("pin",Z("call static:An8 Pin lb_ 1.5 0 0 false 0")); time.sleep(.5); trio("p2"); print(Z("call static:An8 EndOf")[:250]); Z("call static:An8 Un")

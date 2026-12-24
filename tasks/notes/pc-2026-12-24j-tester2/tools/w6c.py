import sys; sys.argv=["x"]
from fw import *
ID="e2e-seen6"; f=Path("C:/ForestCopies/t62/s6")
R_("tab close","select "+ID,"restart "+ID,"wait 1","call %s %s._timer.SelectComparison Best"%(P,M),probe("Stand",620,-640,0),"wait 1",timeout=60); print(q("Animal r2 rabbitGo 640 -661"))
l=[x for x in R_("find rabbitGo max=20")[0].lines if "#" in x]; hs=[re.search(r"#-?\d+",x).group(0) for x in l]
def rp():
    o=[]
    for b in G.run(*["get %s Transform.position"%h for h in hs],errors_ok=True): o.append(e2e.parse_vec(b.lines[0]) if b.lines else None)
    return [ (round(p[0],1),round(p[2],1)) for p in o if p and abs(p[0]-640)<25 and abs(p[2]-662)<25]
watch(); print("rabbits near",rp())
for on in ("true","false","true","false"):
    R_("set ForestOverlay.BushVisitor SphereCollider.enabled "+on,"call static:ForestOverlay.Game.SoundProbe Begin",*to(3.2,"false")); a=rp(); end=time.time()+9; o=[]
    while time.time()<end:
        o.append(rp()); time.sleep(.6)
    q("Snd %s/snd_c.txt"%f.as_posix()); R_("call static:ForestOverlay.Game.SoundProbe End"); s=(f/"snd_c.txt").read_text()
    print("visitor",on,"clock",q("Clock"),"| rabbit",o[::3],"|",[x.split("event:")[-1][:70] for x in s.splitlines() if re.search("bird_fly|songbirds|trap|splash|rabbit",x)])
R_("set ForestOverlay.BushVisitor SphereCollider.enabled true","call %s %s.ToggleReplayCamera"%(P,M))

import sys; sys.argv=["x"]
from fw import *
L=Tail(); ID="e2e-burnB"; fdll(); SP="call static:ForestOverlay.Game.SoundProbe "
if on_(): esc(); time.sleep(1.2)
print("left after ESC",on_(),q("Flames")[:200])
R_("set static:Cheats GodMode false","tp 648.7 93.6 -681.1 0","tab close","select "+ID,"wait .5"); hp=lambda:(G.get("static:TheForest.Utils.LocalPlayer","Stats.Health"),G.get("static:TheForest.Utils.LocalPlayer","Stats.Fullness"))
a=hp(); watch(); R_(SP+"Begin"); 
def J(T,p): 
    R_(*to(T,p),"wait .7",F+"Rec %s/j.txt 9"%OUT.as_posix(),"wait .1",F+"Stop"); D=[l.split("|") for l in open(OUT/"j.txt")]; print("  T %.1f paused %s:"%(T,p),D[0][0].strip(),[(d[1].split("/")[0].replace("ForestOverlay_Actor_",""),d[5]) for d in D[1:]][:8])
R_(*to(16.5,"false")); time.sleep(8.5); b=hp(); print("health",a,b)
q("Snd %s/snd_b.txt"%OUT.as_posix()); print("after playing 16.5 to",q("Clock"))
for T,p in ((26,"true"),(19,"true"),(12,"true"),(12,"false"),(24,"false"),(16,"false"),(24,"true"),(5,"true"),(13,"false")): J(T,p)
R_("shot j3"); shots(OUT,["j3"]); esc(); time.sleep(1.2); print("left after ESC",on_(),q("Flames")[:200],"health",hp()); R_("set static:Cheats GodMode true"); logs_(L); logs2(L)

"""snd.py <tag> step...: step = spot:gap:volume; runs the spot by teleports, prints the timer's and the probe's lines"""
from z import *
pos=lambda: os.path.getsize(q.LOG); tag=sys.argv[1]; D=os.path.dirname(q.DIR)
z=lambda *a: "zone %.2f %.2f %.2f 3.00"%a
A,S1,C1,E1=(808.55,85.41,621.46),(814.59,86.20,621.46),(831.95,87.50,620.12),(861.34,86.64,618.83)
if "setup" in sys.argv:
    for i,c in (("zz-snd1",C1),("zz-snd2",E1)):
        open(D+r"\segments\%s.txt"%i,"w",encoding="utf-8").write("[segment]\nid       = %s\nname     = %s\ncategory = zz\nspawn    = %.2f %.2f %.2f 90.00 0.00\nstart    = %s\ncheck    = %s\nsplit    = Middle\nend      = %s\nsplit    = Finish\n"%((i,i)+A+(z(*S1),z(*c),z(*E1))))
    print(R(["tab close","call BepInEx_Manager OverlayPlugin._host._modules[practice].Reload","get static:PlayerPreferences Volume","set static:Cheats GodMode true"])[-250:])
tp=lambda p: "tp %.2f %.2f %.2f 90"%p
for i,s in enumerate(a for a in sys.argv[2:] if ":" in a):
    sp,g,v=s.split(":"); p=pos(); R(["set static:PlayerPreferences Volume "+v,"go "+sp,"wait 1.6",tp(S1),"wait "+g]+([tp(C1),"wait "+g] if sp.endswith("1") else [])+[tp(E1),"wait .4","shot %s%d"%(tag,i),"wait 3.6"],60)
    print("==",s,"cfg",re.findall(r"= (\w+)",R(["get BepInEx_Manager OverlayPlugin._host._modules[runtimer]._soundsCfg.Value"]))); print("  "+"\n  ".join(re.sub(r" - \d split.*","",x)[:170] for x in log(p,r"checkpoint \d|finished in|^(play|end) |xception|Sounds:")))

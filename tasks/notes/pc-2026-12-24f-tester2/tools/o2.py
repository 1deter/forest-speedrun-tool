from o1 import *
m=t.log.mark(); hover(660,330); go2("f0"); hover(1500,900); 
for i in range(9):
    G.run(D,"wait .3",errors_ok=True)
    if "Preset" in hv()[0]: break
go2("f1"); go2("f2","press Take"); go2("f3",D); go2("f4","press Back"); 
G.run(D,"wait .3",errors_ok=True); go2("f5"); go2("f6","press Take"); go2("f7","press Take")
click(738,642); click(738,696); hover(1500,900); go2("f8")
grid("three",cols=3); print("\n".join(l[:200] for l in t.log.since(m).splitlines() if re.search("currentScheme|xception",l) and "Bridge #" not in l))

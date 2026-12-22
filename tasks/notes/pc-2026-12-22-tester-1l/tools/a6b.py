from wt import *
import subprocess
n=[]
def s(k): S("a6-"+k,w=960,wait=.05); n.append("a6-"+k)
p=pos(); R(["select zzt153","restart zzt153","wait 1.5"]); key("11",.1); time.sleep(.3)
R(["call %s Create.CreateBuilding LeafShelter"%LP,"wait .6"]); s("ghost"); key(SC["e"]); time.sleep(1); s("placed")
t=R(["type TheForest.Buildings.Creation.Craft_Structure"]); print(re.findall(r"#-?\d+  .*",t)[:4]); h=re.search(r"(#-?\d+)  Ghost_",t).group(1)
R(["call %s Craft_Structure.Build"%h,"wait 1"]); s("built"); R(["tp 446 80.5 -4 90","wait 1.5"]); s("end")
print("\n".join(x[:200] for x in log(p,"finished|xception|not found")))
R(["restart zzt153","wait 1"]); key(F2); time.sleep(.6); s("list")
subprocess.run([sys.executable,"sh.py","a6_all","3","760"]+n)

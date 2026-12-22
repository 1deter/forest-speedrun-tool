from s5 import *
KE=["get %s FpCharacter.jumpLand"%LP,"get %s FpCharacter.CanJump"%LP,"get %s FpCharacter.walkSpeed"%LP,"get %s FpCharacter.clampInputVal"%LP,H]
for w in(.1,.6,1.0):
    p=pos(); t=R(["restart "+i,"wait 1.2","tp 428 106 -4","wait .3"]+SET+["wait 1.4","get %s FpCharacter.jumpLand"%LP,"wait %s"%w,"get %s FpCharacter.jumpLand"%LP,"restart "+i,"wait .1"]+KE+["wait .4"]+KE)
    print(w,re.findall(r"\.(jumpLand|CanJump|walkSpeed|clampInputVal) = (\S+)",t),re.findall(r"\[\d\] (\d+)",t)); print("  ",[x for x in log(p,"landing ended|xception|held at")])
    st("after %s"%w); a=xyz(); dn("11"); time.sleep(.4); up("11"); print("   walk",a,xyz())
sheet(3)

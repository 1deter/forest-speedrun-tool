from wt import *
z.PRE="t"
if isOn(): key("4A"); time.sleep(.5)
R(["restart s-3a58ac22f1ef","wait 2"]); k=keyidx("practice.goToSpot"); R(["set %s[%d].Entry.Value F7"%(HB,k)])
p=pos(); watch(); st("watch"); key("41"); time.sleep(3); st("F7 in replay"); L(p); R(["set %s[%d].Entry.Value R"%(HB,k)])
R(["tp 428 78.48 -4","wait 2"]); key("4A"); time.sleep(.5); a=xyz(); flyto(a[0],a[1]+12,a[2],1); st("noclip up"); p=pos(); watch(hold=3); st("watch from noclip"); key(ESC); time.sleep(2); st("after ESC"); print("ground",G("%s FpCharacter.Grounded"%LP),"health",G("%s Stats.Health"%LP)); L(p); dn("11"); time.sleep(.5); up("11"); time.sleep(.3); st("walked"); sheet(3)

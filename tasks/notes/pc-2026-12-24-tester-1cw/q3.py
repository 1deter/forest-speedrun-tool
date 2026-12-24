import sys; sys.path.insert(0,"../mp"); from br import *
Q="restore q3surf"; INC="get static:TheForest.Utils.LocalPlayer IsInCaves"
def show(n,p,t):
    time.sleep(2.2); print("==",n,re.findall(r"IsInCaves = (\w+)",t),re.findall(r"at \(([^)]*)\)",t)[-1:],"private %.0f"%mem()[0])
    for l in log_since(p,r"xception|clean-up|Savestate|savestate|NOT|not come|frame\(s\) of"): print("   ",re.sub(r"^\[\w+\s*:\s*\w+\] ","",l)[:210])
    sys.stdout.flush()
IN=["tp 598.94 69.11 940.89 104","wait 5","axis Vertical 1 2.5","wait 2.7"]
for d in (0.6,1.0):
    p=log_size(); t=bridge(IN+[SPK,"press Take","wait %g"%d,INC,Q,"wait 7",INC,"player",SPK]); show("quick load %.1f s after an entry"%d,p,t)
p=log_size(); t=bridge(IN+["press Take","wait 6",INC,"axis Vertical -1 1.5","wait 1.7",SPK,"press Take","wait 0.8",INC,Q,"wait 7",INC,"player",SPK]); show("quick load 0.8 s after an exit",p,t)

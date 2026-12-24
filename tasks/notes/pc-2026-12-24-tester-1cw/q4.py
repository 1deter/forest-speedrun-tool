"""q4.py <seconds after Take>...: Quick load that long after an entry, the player's place every 0.5 s"""
import sys; sys.path.insert(0,"../mp"); from br import *
for d in sys.argv[1:]:
    p=log_size(); c=["tp 598.94 69.11 940.89 104","wait 5","axis Vertical 1 2.5","wait 2.7","press Take","wait "+d,"player","restore q3surf"]
    for i in range(14): c+=["player","wait 0.5"]
    t=bridge(c); q=re.findall(r"'player' at \(([^)]*)\)[^\n]*\n\s*in caves (\w+), speed ([\d.]+)",t); print("==",d," ".join("(%s)%s/%s"%(a.replace(" ",""),b[0],s) for a,b,s in q)); time.sleep(2.2)
    for l in log_since(p,r"xception|MoveWatch|clean-up|Savestate"): print("   ",re.sub(r"^\[\w+\s*:\s*\w+\] ","",l)[:230])
    sys.stdout.flush()

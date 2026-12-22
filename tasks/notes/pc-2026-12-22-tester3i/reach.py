"""reach.py: B: capsule and joints standing, crouched, sprinting 2 s"""
import wp,os
R="call static:RD524Re "; O="C:/ForestCopies/x3/out/reach.txt"
if os.path.exists(O): os.remove(O)
L=["R.Stop","call static:RD524Hp World true","restart s-7e572a000001","wait 2","tp 650 95.3 -693 0","wait 1.5",R+"On","wait 2",R+"Off %s stand"%O,"hold Crouch 3","wait 1",R+"On","wait 1.2",R+"Off %s crouch"%O,"wait 1.5","axis Vertical 1 3.2","hold Run 3.2","wait 1",R+"On","wait 2",R+"Off %s sprint"%O,"wait 1"]
for c,t in wp.go("\n".join(L),40,True):
    if "rror" in t: print(c[-60:],"=>",t[:200])
print(open(O).read())

"""cv1.py: run zz-c: the first death by a fall, wake in Cave 2, a few steps, the run ends there"""
import pf1, p507
from pf1 import *
p507.ID=pf1.ID="zz-c"
def end():
    print(P()); R(["axis Vertical 1 2","wait 3"]); S("c_end"); print(P()); fin(); print("inCaves",G("static:TheForest.Utils.LocalPlayer IsInCaves"))
if __name__=="__main__":
    for a in sys.argv[1:]: globals()[a]() if a=="end" else getattr(pf1,a)()
